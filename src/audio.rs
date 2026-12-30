//! Shared PCM mixer. No disk access in the device callback.
use std::sync::mpsc::{sync_channel, Receiver, SyncSender};
fn clips() -> Vec<Vec<f32>> {
    let mut b = &include_bytes!("../assets/Efeitos.bin")[..];
    let mut out = vec![];
    for _ in 0..8 {
        let n = u32::from_le_bytes(b[..4].try_into().unwrap()) as usize;
        b = &b[4..];
        out.push(
            b[..n * 2]
                .chunks_exact(2)
                .map(|p| i16::from_le_bytes([p[0], p[1]]) as f32 / 32768.)
                .collect(),
        );
        b = &b[n * 2..];
    }
    let mut noise = 0.;
    out.push(
        (0..34000)
            .map(|i| {
                let t = i as f32 / 48000.;
                noise += 0.054 * (rand::random::<f32>() * 2. - 1. - noise);
                let bass =
                    (std::f32::consts::TAU * (92. * t + 10. * (1. - (-t * 35.).exp()))).sin();
                (t * 300.).min(1.)
                    * ((34000 - i) as f32 / 2000.).min(1.)
                    * (0.52 * bass * (-7. * t).exp()
                        + 0.41 * noise * (-35. * (t - 0.25).powi(2)).exp())
            })
            .collect(),
    );
    out
}

fn mixer(rx: Receiver<(usize, f32)>, rate: u32) -> impl FnMut(usize, &mut dyn FnMut(f32)) {
    let clips = clips();
    let ratio = 48000. / rate as f32;
    let mut voices: Vec<(usize, f32, f32)> = Vec::with_capacity(16);
    move |frames, emit| {
        for (id, gain) in rx.try_iter() {
            if gain == 0. {
                voices.clear();
                continue;
            }
            if voices.len() == 16 {
                voices.remove(0);
            }
            voices.push((
                id,
                0.,
                gain * match id {
                    6 => 0.7,
                    7 => 0.85,
                    _ => 1.,
                },
            ));
        }
        for _ in 0..frames {
            let mut sample = 0.;
            voices.retain_mut(|(id, offset, gain)| {
                let clip = &clips[*id];
                sample += clip[*offset as usize] * *gain;
                *offset += ratio;
                *offset < clip.len() as f32
            });

            emit(sample.clamp(-1., 1.));
        }
    }
}
#[cfg(windows)]
mod native {
    use super::*;
    use cpal::{
        traits::{DeviceTrait, HostTrait, StreamTrait},
        FromSample, Sample, SizedSample,
    };
    pub struct Audio {
        tx: SyncSender<(usize, f32)>,
        _stream: Option<cpal::Stream>,
    }
    fn stream<T: SizedSample + Sample + FromSample<f32>>(
        device: &cpal::Device,
        config: &cpal::StreamConfig,
        rx: Receiver<(usize, f32)>,
    ) -> Option<cpal::Stream> {
        let mut mix = mixer(rx, config.sample_rate.0);
        let channels = config.channels as usize;
        device
            .build_output_stream(
                config,
                move |buf: &mut [T], _| {
                    let mut frames = buf.chunks_exact_mut(channels);
                    mix(frames.len(), &mut |value| {
                        frames.next().unwrap().fill(T::from_sample(value))
                    });
                },
                |_| {},
                None,
            )
            .ok()
    }
    impl Audio {
        pub fn new() -> Self {
            let (tx, rx) = sync_channel(64);
            let output = (|| {
                let device = cpal::default_host().default_output_device()?;
                let c = device.default_output_config().ok()?;
                let s = match c.sample_format() {
                    cpal::SampleFormat::F32 => stream::<f32>(&device, &c.config(), rx),
                    cpal::SampleFormat::I16 => stream::<i16>(&device, &c.config(), rx),
                    cpal::SampleFormat::U16 => stream::<u16>(&device, &c.config(), rx),
                    _ => None,
                }?;
                s.play().ok()?;
                Some(s)
            })();
            Self {
                tx,
                _stream: output,
            }
        }
        pub fn send(&self, id: usize, gain: f32) {
            let _ = self.tx.try_send((id, gain));
        }
    }
}

#[cfg(target_os = "android")]
mod native {
    use super::*;
    use ndk::audio::*;
    pub struct Audio {
        tx: SyncSender<(usize, f32)>,
        _stream: Option<AudioStream>,
    }
    impl Audio {
        pub fn new() -> Self {
            let (tx, rx) = sync_channel(64);
            let mut mix = mixer(rx, 48000);
            let output = (|| {
                let stream = AudioStreamBuilder::new()
                    .ok()?
                    .channel_count(1)
                    .sample_rate(48000)
                    .format(AudioFormat::PCM_Float)
                    .data_callback(Box::new(move |_, ptr, count| {
                        if count > 0 && !ptr.is_null() {
                            // AAudio supplies count writable mono f32 frames for this callback only.
                            let mut out = unsafe {
                                std::slice::from_raw_parts_mut(ptr.cast::<f32>(), count as usize)
                            }
                            .iter_mut();
                            mix(out.len(), &mut |value| *out.next().unwrap() = value);
                        }
                        AudioCallbackResult::Continue
                    }))
                    .open_stream()
                    .ok()?;
                stream.request_start().ok()?;
                Some(stream)
            })();
            Self {
                tx,
                _stream: output,
            }
        }
        pub fn send(&self, id: usize, gain: f32) {
            let _ = self.tx.try_send((id, gain));
        }
    }
}
#[cfg(any(windows, target_os = "android"))]
pub use native::Audio;
#[cfg(not(any(windows, target_os = "android")))]
pub struct Audio;
#[cfg(not(any(windows, target_os = "android")))]
impl Audio {
    pub fn new() -> Self {
        Self
    }
    pub fn send(&self, _: usize, _: f32) {}
}
#[test]
fn pcm_bursts() {
    let (tx, rx) = sync_channel(64);
    let mut render = mixer(rx, 44100);
    for id in (0..9).chain(std::iter::repeat_n(0, 20)) {
        tx.send((id, 0.8)).unwrap();
        let mut peak = 0f32;
        render(4096, &mut |x| {
            assert!(x.abs() <= 1.);
            peak = peak.max(x.abs())
        });
        assert!(peak > 0.);
    }
    tx.send((0, 0.)).unwrap();
    render(256, &mut |x| assert_eq!(x, 0.));
}
