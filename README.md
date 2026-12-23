# Lapassay

[![CI](https://github.com/nobackhand/lapassay/actions/workflows/ci.yml/badge.svg)](https://github.com/nobackhand/lapassay/actions/workflows/ci.yml)

**How fast is your Windows laptop, and does it slow down when it gets hot?**

Lapassay measures the processor, the memory and the graphics chip and gives you one score. A second test keeps the laptop busy for several minutes and tells you how much speed it loses. A third compares running on battery with running on the charger.

Everything stays on your computer. There is no account and no upload, and the code makes no network calls.

## Get started

You need Windows 10 or 11 on an Intel or AMD processor (x64). There is nothing to install.

1. Open [Releases](https://github.com/nobackhand/lapassay/releases/latest) and download the file with `gui` in its name. If it is a zip, right-click it and choose *Extract All* first. Keep the extracted files together: the AI test needs the `models` folder.
2. Put it in a folder of its own. Results are saved in a `results` folder there.
3. Double-click `lapassay-gui.exe`.
4. Windows may say **"Windows protected your PC"**. It does this for programs that are not signed, and Lapassay is not signed yet. If you downloaded the file from this page, choose *More info*, then *Run anyway*.
5. Plug in the charger, close other programs, and press **RUN**. The fans may get loud. That is normal.

The orange *PREFLIGHT* box at the top lists optional settings. You can ignore it for a first run.

When the run is done, **VIEW REPORT** opens the full result in your browser.

## What the numbers mean

- **Overall score.** Higher is faster. 1000 stands for a mid-range laptop from 2024, 2000 for twice that. The 1000 mark is this project's own estimate, not an average of measured laptops, so read it as a rough guide.
- **CPU and GPU.** The same scale for the processor and for the graphics chip. If you do not play games or edit video, the CPU score matters more to you.
- **Confidence** (from version 0.7.0). How repeatable the result is, not how good the laptop is. A first run normally says LOW.

**Is my laptop as fast as it should be?** Lapassay has no list of other laptops to check against. The best comparison is a run on the same model, or an earlier run on yours: the *HISTORY* tab lists your runs. Compare runs made with the same version of Lapassay.

**Does it get slow when hot?** Open the *SUSTAINED* tab, leave it at 10 minutes and press **START**. Lapassay compares the first 30 seconds with the last minute and reports *Throttle detected* if either chip lost more than 5 %. That alone is not a fault: laptops run extra fast for a short time and then settle. What counts is how large the drop is. Set Windows not to sleep during the test.

**Does it get slow on battery?** The *BATTERY ⇄ AC* tab runs everything twice and tells you when to unplug.

## Sharing a result

The normal report and the names of the result files contain your computer's name. **EXPORT (REDACTED)** makes a report without the computer name and the exact processor and graphics models. Check the file name too before you send it.

## Remove it again

Lapassay has no installer and does not add itself to Windows.

1. Delete the program and the `results` folder next to it. If you ran it as administrator, also look for `C:\Windows\System32\results`.
2. Windows keeps a few unpacked files in `%TEMP%\.net`, in folders whose names start with `lapassay`. You can delete those as well.
3. If you turned on Developer Mode or installed the PawnIO driver for Lapassay, turn that off or uninstall it in *Settings*.

## More exact results (optional)

The program works without any of this.

- **Developer Mode** (*Settings → System → For developers*) lets Lapassay hold the graphics chip at a fixed speed. Without it, graphics scores can vary by about 10–30 % from run to run. The fixed speed can be lower than the usual one, so do not compare scores made with and without it. Developer Mode also loosens some Windows restrictions; turn it off when you are done.
- **Run as administrator** only affects the readings for power and temperature, not the score.
- **Repeat the run** (from version 0.7.0). `lapassay.exe run --repeat 3` reports the middle value and the spread.

### Administrator rights and the driver

Processor power, and on many laptops its temperature, can only be read through a kernel driver. The sensor library Lapassay uses ([LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) 0.9.6) works with a driver called [PawnIO](https://github.com/namazso/PawnIO). Lapassay does not contain or install it. If it is missing, those readings stay empty and the scores are the same.

A kernel driver runs with the highest rights Windows has, so install one only if you want these readings. Earlier versions of this page said that Lapassay installs a driver called WinRing0. That was wrong.

## Command line and building from source

`lapassay.exe` does the same without a window; `lapassay.exe --help` lists all commands. To build both yourself you need the .NET 8 SDK:

```
dotnet build -c Release
```

CLI:
```
.\src\Lapassay.Cli\bin\Release\net8.0\win-x64\lapassay.exe run --out .\results\run.json
.\src\Lapassay.Cli\bin\Release\net8.0\win-x64\lapassay.exe sustained --duration 600
```

GUI:
```
.\src\Lapassay.Gui\bin\Release\net8.0\win-x64\lapassay-gui.exe
```

Options for `run`:
- `--cpu` / `--gpu` (or neither = both), `--out <path>`, `--repeat N`, `--cpu-n N`, `--gpu-n N` (other sizes than the default get no score)

Options for `sustained`:
- `--duration SEC` (default 600), `--out <path>`. Ctrl-C to stop early.

## What is measured

| Benchmark | Description | Metric |
|---|---|---|
| `cpu.sgemm.fp32.1024` | 1024³ dense FP32 matmul with `System.Numerics.Vector<float>` SIMD, parallelized | GFLOPS |
| `cpu.aes128cbc` | AES-128-CBC encryption of a 16 MB buffer (hits AES-NI when available) | MB/s |
| `cpu.sha256` | SHA-256 of a 16 MB buffer (hits SHA-NI on Intel Goldmont+/AMD Zen+) | MB/s |
| `cpu.zstd.level3` | Zstd level-3 compression over a 4 MB semi-compressible buffer | MB/s |
| `cpu.fft.c2c.4096` | 1D complex Cooley-Tukey radix-2 FFT, n=4096, in-place | MFLOPS |
| `cpu.mandelbrot.2048` | 2048×2048, max 256 iter, `Vector<double>` SIMD, parallelized | Mpix/s |
| `cpu.stream.triad` | McCalpin STREAM Triad, arrays 32 MB each | GB/s |
| `cpu.latency.pointerchase` | Single-threaded 64-byte-stride shuffled linked-list chase over 32 MB (on chips with a larger cache this measures the cache, not the memory) | ns/access |
| `cpu.scaling.efficiency` | Sweeps SGEMM at 1, 2, 4, ..., physical_cores threads. Reports the GFLOPS curve and a single "efficiency at full cores" % | % |
| `gpu.matmul.fp32.2048` | 2048³ D3D12 compute-shader matmul with timestamp-query timing | GFLOPS |
| `gpu.matmul.fp16alu.2048` | Same matmul with `min16float` — FP16 **ALU** throughput (not tensor cores); on many GPUs this is ≈ or below FP32 | GFLOPS |
| `gpu.ai.squeezenet` | SqueezeNet 1.0 inference via ONNX Runtime + DirectML (runs on any Windows GPU/NPU) | inf/s |

MB/s means 1,048,576 bytes per second here; GB/s means 1,000,000,000.

Each run also records power, temperature and processor clock every 100 ms, as far as the laptop reports them, and saves a summary in the JSON result.

## Tech stack

- .NET 8 / C#
- D3D12 via [Vortice.Windows](https://github.com/amerkoleci/Vortice.Windows)
- CPU/GPU/power telemetry via [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)
- Environment capture via WMI (`Win32_Processor`, `Win32_VideoController`, `Win32_PhysicalMemory`)

## License

[MIT](./LICENSE). The "AS IS" clause is meaningful here — this tool intentionally pushes CPU and GPU to sustained thermal limits. Run it on hardware you're comfortable stressing.
