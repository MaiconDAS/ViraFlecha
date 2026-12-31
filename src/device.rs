use crate::performance::{Pacer, Quality};
use crate::{app::*, view::View};
use jni::{
    objects::{JObject, JValue},
    JavaVM,
};
use std::sync::{
    atomic::{AtomicBool, Ordering},
    Mutex,
};
static BACK: AtomicBool = AtomicBool::new(false);
static UI: Mutex<Option<eframe::egui::Context>> = Mutex::new(None);
#[no_mangle]
pub extern "system" fn Java_com_maicondas_viraflecha_GameActivity_back(
    _: jni::JNIEnv,
    _: jni::objects::JClass,
) {
    BACK.store(true, Ordering::Release);
    if let Ok(ui) = UI.lock() {
        if let Some(ctx) = ui.as_ref() {
            ctx.request_repaint();
        }
    }
}
pub fn action(app: &android_activity::AndroidApp, id: i32) {
    // AndroidApp owns the VM and global Activity reference throughout this call.
    let Ok(vm) = (unsafe { JavaVM::from_raw(app.vm_as_ptr().cast()) }) else {
        return;
    };
    let Ok(mut env) = vm.attach_current_thread() else {
        return;
    };
    let activity = unsafe { JObject::from_raw(app.activity_as_ptr().cast()) };
    let result: jni::errors::Result<()> = env.with_local_frame(8, |env| {
        env.call_method(&activity, "action", "(I)V", &[JValue::Int(id)])?;
        Ok(())
    });
    if result.is_err() {
        let _ = env.exception_clear();
    }
}
#[derive(Default)]
pub struct Device {
    pub silent: bool,
    pub bars: bool,
    pub hand: usize,
    pub quality: Quality,
    pub pacer: Pacer,
}
impl App {
    pub fn init_device(&mut self, ctx: &eframe::egui::Context) {
        BACK.store(false, Ordering::Release);
        if let Ok(mut guard) = UI.lock() {
            *guard = Some(ctx.clone());
        }
        let Some(app) = &self.mobile else { return };
        if let Some(p) = app.internal_data_path() {
            if let Ok(b) = std::fs::read(p.join("device.v5")) {
                if let [silent, bars, hand, ..] = b[..] {
                    self.device = Device {
                        silent: silent != 0,
                        bars: bars != 0,
                        hand: hand.min(2) as usize,
                        quality: Quality::load(b.get(3).copied().unwrap_or(1)),
                        pacer: Pacer::default(),
                    };
                }
            }
        }
        action(app, 10 + self.device.quality as i32);
        action(app, if self.device.bars { 2 } else { 1 });
    }
    pub fn device_back(&mut self, v: &mut View) {
        if !BACK.swap(false, Ordering::AcqRel) {
            return;
        }
        v.click = false;
        if self.updates.visible() {
            v.esc = true;
            return;
        }
        match self.page {
            Page::Home | Page::Theme => {
                if let Some(app) = &self.mobile {
                    action(app, 0)
                }
            }
            Page::Name if self.data.name.is_empty() => self.go(Page::Theme),
            Page::Play if self.game.lesson != 0 => self.leave(),
            _ => v.esc = true,
        }
    }
    pub fn device_settings(&mut self, v: &View) {
        let mut changed = false;
        let tall = v.portrait();
        for (i, key) in ["haptics", "fullscreen"].iter().enumerate() {
            let y = if tall {
                -122. + 68. * i as f32
            } else {
                -127. + 48. * i as f32
            };
            let on = if i == 0 {
                !self.device.silent
            } else {
                !self.device.bars
            };
            v.label(-64., y, 310., 20., v.fg, v.t(key));
            if v.button(
                160.,
                y,
                104.,
                if tall { 56. } else { 41. },
                if on { "✓" } else { "○" },
                on,
            ) {
                if i == 0 {
                    self.device.silent = on;
                } else {
                    self.device.bars = on;
                }
                if let Some(app) = &self.mobile {
                    if i == 1 {
                        action(app, if on { 2 } else { 1 });
                    } else if !on {
                        action(app, 5);
                    }
                }
                changed = true;
            }
        }
        v.label(
            0.,
            if tall { 2. } else { -38. },
            495.,
            19.,
            v.fg,
            v.t("hand"),
        );
        for (i, key) in ["standard", "leftHand", "rightHand"].iter().enumerate() {
            if v.button(
                (i as f32 - 1.) * 168.,
                if tall { 57. } else { 1. },
                160.,
                if tall { 61. } else { 44. },
                v.t(key),
                self.device.hand == i,
            ) {
                self.device.hand = i;
                changed = true;
            }
        }
        v.label(
            0.,
            if tall { 137. } else { 54. },
            490.,
            19.,
            v.fg,
            v.t("performance"),
        );
        for (i, key) in ["eco", "balanced", "nativeRate"].iter().enumerate() {
            let q = Quality::load(i as u8);
            let y = if tall { 205. } else { 101. };
            let x = (i as f32 - 1.) * 182.;
            if v.button(
                x,
                y,
                174.,
                if tall { 72. } else { 49. },
                v.t(key),
                self.device.quality == q,
            ) {
                self.device.quality = q;
                self.device.pacer = Pacer::default();
                changed = true;
                if let Some(app) = &self.mobile {
                    action(app, 10 + i as i32);
                }
            }
            v.label(
                x,
                y + if tall { 53. } else { 39. },
                174.,
                15.,
                if self.device.quality == q {
                    v.mint
                } else {
                    v.muted
                },
                ["30 FPS", "60 FPS", v.t("screenRate")][i],
            );
        }
        if changed {
            if let Some(root) = self.mobile.as_ref().and_then(|a| a.internal_data_path()) {
                if std::fs::write(
                    root.join("device.v5"),
                    [
                        self.device.silent as u8,
                        self.device.bars as u8,
                        self.device.hand as u8,
                        self.device.quality as u8,
                    ],
                )
                .is_err()
                {
                    self.toast(v.t("error").into());
                }
            }
            v.ctx.request_repaint();
        }
    }
}
