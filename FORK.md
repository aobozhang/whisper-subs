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
- Routing (`Controller/TranslationRoute.cs`) adds `TranslationEngine.WorkerTarget`; it accepts any
  source language (the LLM translates from whatever the audio is), while Canary targets still
  require English audio.
- Canary-only targets (`nl`, `de`, …) on an OpenAI-dialect row are still rejected, and the local
  Canary / Qwen3 aligner behaviour is unchanged.
- **Language detection without local Whisper:** for titles with no usable audio-language tag the
  plugin now asks the active engine (an OpenAI-compatible worker's `verbose_json` reply, or
  local Whisper when that is what runs) before naming the original subtitle, instead of leaving
  the language as `auto`. `ResolveLanguagesForItemAsync` in `SubtitleManager` reuses the
  translation probe result, so detection runs once per item.
- The settings page has a Chinese quick-start guide (fork-only) at the top covering the akou
  panel warning, worker row fields, automation switches and the `zh` target.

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

All tests pass (8 new in `WhisperSubs.Tests/WorkerOnlyTargetTests.cs`). The built
`WhisperSubs.dll` (4.19.2.0) loads in Jellyfin 12.4.0 with a folder `meta.json` carrying
`targetAbi: 12.4.0.0`.

## License

GPL-3.0-or-later, inherited from upstream. All modifications in this fork are released under the
same license.
