#![windows_subsystem = "windows"]
#[cfg(windows)]
fn main() {
    use eframe::egui;
    use std::path::PathBuf;
    let Some(root) = std::env::var_os("LOCALAPPDATA").map(PathBuf::from) else {
        return;
    };
    let folder = desktop().unwrap_or_else(|| {
        PathBuf::from(std::env::var_os("USERPROFILE").unwrap_or_default()).join("Desktop")
    });
    let mut viewport = egui::ViewportBuilder::default()
        .with_inner_size([1100., 680.])
        .with_min_inner_size([900., 550.])
        .with_maximized(true);
    let icon = include_bytes!("../assets/ViraFlecha.ico");
    let off = u32::from_le_bytes(icon[114..118].try_into().unwrap()) as usize;
    if let Ok(pic) = eframe::icon_data::from_png_bytes(&icon[off..]) {
        viewport = viewport.with_icon(pic)
    }
    let options = eframe::NativeOptions {
        viewport,
        renderer: eframe::Renderer::Wgpu,
        ..Default::default()
    };
    let result = eframe::run_native(
        "ViraFlecha",
        options,
        Box::new(move |cc| Ok(Box::new(viraflecha::App::new(cc, root, folder)?))),
    );
    if let Err(error) = result {
        rfd::MessageDialog::new()
            .set_title("ViraFlecha")
            .set_description(error.to_string())
            .set_level(rfd::MessageLevel::Error)
            .show();
    }
}
#[cfg(windows)]
fn desktop() -> Option<std::path::PathBuf> {
    use std::os::windows::ffi::OsStringExt;
    #[link(name = "shell32")]
    extern "system" {
        fn SHGetFolderPathW(hwnd: usize, id: i32, token: usize, flags: u32, path: *mut u16) -> i32;
    }
    let mut b = [0u16; 260];
    // CSIDL_DESKTOPDIRECTORY honors redirected desktop paths.
    if unsafe { SHGetFolderPathW(0, 0x10, 0, 0, b.as_mut_ptr()) } != 0 {
        return None;
    }
    Some(std::ffi::OsString::from_wide(&b[..b.iter().position(|v| *v == 0)?]).into())
}
#[cfg(not(windows))]
fn main() {}
