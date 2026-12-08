# Offline YM3812 renderer dependency

- Upstream: https://github.com/aaronsgiles/ymfm
- Exact revision: `81aec25ccbb98f4873a255f7551ac4dadac59b4a`
- Copyright (c) 2021, Aaron Giles. BSD 3-Clause License: [LICENSE](LICENSE).
- Files are unmodified upstream sources, extracted from this exact Git commit. SHA-256 identities are checked by `../../Render-OpeningWav.py` before compilation.
- Only the headers and translation units required to link `ymfm::ym3812` are included. ADPCM/PCM classes share upstream OPL compilation dependencies; Sea2's renderer uses neither ROMs nor ADPCM/PCM engines.
- This is an **offline development tool**, not a Unity/Tuanjie runtime plugin, framework, or installed system package. Existing `g++` is used; no upstream build/install scripts are run.

Rebuild and render from the project root:

```text
python tools/Render-OpeningWav.py --self-test
python tools/Render-OpeningWav.py
python tools/Render-OpeningWav.py --first-pass
```

The complete bridge source (`../../Render-OpeningOpl.cpp`), converter, license and corresponding library sources are present for rebuilding. Generated executables/PCM/WAV are under ignored `Builds/`, not checked into the project.

The default output is a **conditional 4096-IRQ original-score excerpt** (14.06s). `--first-pass` renders all 858 firstpass note tokens (68.78s), stopping before the synchronized first FF repeat/end/callback effects; no ending is invented. Neither is full-lifecycle or original-runtime acceptance. Instrument registers come from the fixed original score; no MIDI instruments or replacement recordings are used. The chip model includes YM3812 envelope, phase, waveform, feedback and YM3014 DAC quantization. Upstream itself notes that YM3812 mixing details need verification (`ymfm_opl.cpp`); this is not a claim of measured hardware identity. Nominal clocks, collapsed reset pre-roll, zero CPU/I/O spacing and linear PCM sample-rate conversion are stated in the generated manifest. No analog output filter, EQ, gain normalization or invented song ending is added.
