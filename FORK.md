# Fork notes: worker-only Chinese (zh) translation target

This is a fork of [GeiserX/whisper-subs](https://github.com/GeiserX/whisper-subs) (GPL-3.0-or-later,
see [LICENSE](LICENSE)). It adds one feature: translation targets beyond English for
**OpenAI-compatible remote workers** that accept a `target_language` form field.

## What changed

Upstream remote workers with the OpenAI dialect can only translate into English
(`/v1/audio/translations`) or, with the CrispASR dialect, into the 24 Canary European languages.
This fork adds a "worker-only" target list (`Setup/CanaryCatalog.cs`) containing **`zh`
(Chinese)**:

- Translation target `zh` is accepted by worker rows with dialect `OpenAI-compatible` and shown
  in the settings page ("More target languages"), in per-title "Translate into…" and in user
  requests.
- For a non-English target on an OpenAI-dialect worker, `RemoteWhisperProvider` now calls
  `POST /v1/audio/transcriptions` with fields `model`, `response_format`, `language=<source>`
  and **`target_language=<target>`** instead of `/v1/audio/translations`.
- Routing (`Controller/TranslationRoute.cs`) adds `TranslationEngine.WorkerTarget`; an English
  audio source is still required (same rule as the Canary targets).
- Canary-only targets (`nl`, `de`, …) on an OpenAI-dialect row are still rejected, and the local
  Canary / Qwen3 aligner behaviour is unchanged.

The companion server that understands `target_language` and translates through an LLM
(DeepSeek by default) is <https://github.com/aobozhang/tinyasr-server>.

## Worker row used with that server

- Endpoint URL: `http://<host>:12017` (base URL, no `/v1`)
- Dialect: `OpenAI-compatible`
- Model: `tinyasr-fast`
- Translation targets: `en, zh`

## Build and test

```sh
dotnet build -c Release WhisperSubs.csproj
dotnet test WhisperSubs.Tests/WhisperSubs.Tests.csproj
```

2734 tests pass (8 new in `WhisperSubs.Tests/WorkerOnlyTargetTests.cs`). The built
`WhisperSubs.dll` (4.19.0.0) loads in Jellyfin 12.4.0 with a folder `meta.json` carrying
`targetAbi: 12.4.0.0`.

## License

GPL-3.0-or-later, inherited from upstream. All modifications in this fork are released under the
same license.
