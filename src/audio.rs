//! Shared PCM mixer. No disk access in the device callback.
use std::sync::mpsc::{sync_channel, Receiver, SyncSender};
// One continuous airflow for all white arrows. Launches renew the breeze
// without resetting the filter state, stacking samples or cutting off a tail.
struct Breeze {
    seed: u32,
    dt: f32,
    age: f32,
    gain: f32,
    level: f32,
    color: f32,
    filters: [f32; 6],
}
impl Breeze {
    fn new(rate: u32) -> Self {
        Self {
            seed: 0x620fe1b3,
            dt: 1. / rate as f32,
            age: 1.,
            gain: 0.,
            level: 0.,
            color: 0.,
            filters: [0.; 6],
        }
    }
    fn launch(&mut self, gain: f32) {
        self.age = 0.;
        self.gain = gain;
    }
    fn next(&mut self) -> f32 {
        if self.age >= 0.30 {
            return 0.;
        }
        self.age += self.dt;
        // A soft swell followed by a long, rounded release. Smooth even the
        // control signals so a second launch halfway through never creates a step.
        let x = ((self.age - 0.042) / 0.164).clamp(0., 1.);
        let target = self.gain * (1. - x * x * (3. - 2. * x));
        let smooth = (self.dt * 84.).min(1.);
        self.level += smooth * (target - self.level);
        self.color += self.dt * 56. * ((1. - self.age * 6.8).max(0.) - self.color);
        self.seed ^= self.seed << 13;
        self.seed ^= self.seed >> 17;
        self.seed ^= self.seed << 5;
        let mut wind = self.seed as i32 as f32 / 2147483648.;
        let [a, b, c, d, e, f] = &mut self.filters;
        let cutoff = |hz: f32| {
            let k = std::f32::consts::TAU * hz * self.dt;
            k / (1. + k)
        };
        let high = cutoff(400. + self.color * 560.);
        let low = cutoff(1030. + self.color * 1650.);
        for stage in [a, b, c] {
            *stage += high * (wind - *stage);
            wind -= *stage;
        }
        for stage in [d, e, f] {
            *stage += low * (wind - *stage);
            wind = *stage;
        }
        wind * self.level * 0.74 * ((0.30 - self.age) * 40.).clamp(0., 1.)
    }
}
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
    let mut breeze = Breeze::new(rate);
    let ratio = 48000. / rate as f32;
    let mut voices: Vec<(usize, f32, f32)> = Vec::with_capacity(16);
    move |frames, emit| {
        for (id, gain) in rx.try_iter() {
            if gain == 0. {
                voices.clear();
                breeze = Breeze::new(rate);
                continue;
            }
            if id == 0 {
                breeze.launch(gain);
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
            let mut sample = breeze.next();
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
        pub fn focus(&mut self, active: bool) {
            if let Some(stream) = self._stream.as_mut() {
                if active {
                    let _ = stream.request_start();
                } else {
                    let _ = stream.request_pause();
                }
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
#[test]
fn rapid_air_strokes() {
    for rate in [22050u32, 44100, 48000, 96000] {
        let mut air = Breeze::new(rate);
        air.launch(1.);
        let mut rms = |ms: u32| {
            let n = rate * ms / 1000;
            ((0..n).map(|_| air.next().powi(2)).sum::<f32>() / n as f32).sqrt()
        };
        let onset = rms(5);
        let rise = rms(25);
        let body = rms(50);
        let fall = rms(70);
        let tail = rms(100);
        println!("{rate} Hz: {onset} {rise} {body} {fall} {tail}");
        assert!(
            onset < body * 0.4 && rise < body && body > 0.01 && fall < body && tail < fall * 0.4
        );
        let (tx, rx) = sync_channel(64);
        let mut mix = mixer(rx, rate);
        for _ in 0..32 {
            tx.send((0, 1.)).unwrap();
            let mut peak = 0f32;
            mix((rate / 40) as usize, &mut |s| peak = peak.max(s.abs()));
            assert!(peak > 0.01 && peak < 0.7);
        }
        mix(rate as usize / 3, &mut |_| {});
        mix(100, &mut |s| assert_eq!(s, 0.));
    }
}
