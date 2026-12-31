<p align="center">
  <img src="docs/images/banner.svg" alt="WhisperSubs" width="900"/>
</p>

<p align="center">
  <a href="https://github.com/GeiserX/whisper-subs/releases"><img src="https://img.shields.io/github/v/release/GeiserX/whisper-subs?style=flat-square&logo=github&color=F2B33D" alt="Release"></a>
  <a href="https://github.com/GeiserX/whisper-subs/actions/workflows/build-release.yml"><img src="https://img.shields.io/github/actions/workflow/status/GeiserX/whisper-subs/build-release.yml?branch=main&style=flat-square&label=tests" alt="Tests"></a>
  <a href="https://github.com/GeiserX/whisper-subs/blob/main/LICENSE"><img src="https://img.shields.io/github/license/GeiserX/whisper-subs?style=flat-square" alt="License"></a>
  <a href="https://github.com/GeiserX/whisper-subs/stargazers"><img src="https://img.shields.io/github/stars/GeiserX/whisper-subs?style=flat-square" alt="Stars"></a>
  <a href="https://codecov.io/gh/GeiserX/whisper-subs"><img src="https://img.shields.io/codecov/c/github/GeiserX/whisper-subs?style=flat-square" alt="Coverage"></a>
  <a href="https://owndata.club/projects/jellyfin/"><img src="https://owndata.club/assets/badge/member.svg" alt="Member of OwnDataClub"></a>
</p>

**WhisperSubs** is a Jellyfin plugin that writes subtitles for the titles in your library that have none, by transcribing their audio with local AI models. Download providers such as OpenSubtitles only serve what someone has uploaded, and Bazarr's Whisper path needs a second service running beside it; WhisperSubs runs inside Jellyfin and makes the subtitle from the audio, in the audio's own language, and can translate it into English or, from English audio, into 24 more languages. Transcription runs on hardware you control: an [akou](https://github.com/GeiserX/akou) server next to Jellyfin by default, or this Jellyfin server itself, plus any workers you add, and your media never reaches a third-party cloud unless you deliberately configure one.

<p align="center"><img src="docs/images/screenshots/playback.jpg" alt="Tears of Steel playing in Jellyfin with the subtitle track WhisperSubs made from its audio" width="880"></p>

> **This repository is a fork of [GeiserX/whisper-subs](https://github.com/GeiserX/whisper-subs)**
> ([GPL-3.0-or-later](LICENSE)). The upstream README content below is kept for reference; the
> fork changes and how to deploy them are described here first. Full change list:
> [FORK.md](FORK.md).
>
> **What this fork adds:**
> - a worker-only **Chinese (`zh`)** translation target for OpenAI-compatible remote workers
>   (sent as a `target_language=zh` form field), so Jellyfin can get Chinese subtitles from a
>   transcription service you host;
> - **language detection for untagged audio through the configured OpenAI-compatible worker**
>   (the worker answers `verbose_json` with `language`), so no local `whisper-cli` or Whisper
>   model is needed on the Jellyfin host at all;
> - a Chinese quick-start guide at the top of the plugin settings page.
>
> It pairs with [tinyasr-server](https://github.com/aobozhang/tinyasr-server): a Rust TinyASR
> OpenAI-compatible server (37 language packs / 94 language codes, downloaded on demand) that
> transcribes, auto-detects and translates subtitle cues through an LLM (DeepSeek by default).
> Verified to load on Jellyfin 12.4.0; release assets include `meta.json` (`targetAbi
> 12.4.0.0`).

## Fork quick start

### 1. Run the companion server (tinyasr-server)

```bash
# On the Docker host, e.g. 192.168.x.x — exposes 12017/tcp
git clone https://github.com/aobozhang/tinyasr-server.git
cd tinyasr-server
cp .env.example .env    # set WHISPER_API_KEY and WHISPER_TRANSLATE_API_KEY (DeepSeek)
docker compose up -d --build
curl -s http://<host>:12017/health    # {"status":"ok"}
```

`tinyasr-server` supports `GET /v1/health`, `GET /v1/models`, `GET /v1/languages`,
`POST /v1/audio/transcriptions` (`file`, `model`, `language`, `response_format` (`json`/`text`/
`srt`/`vtt`/`verbose_json`), `target_language`) and `POST /v1/audio/translations` (always to
English). English/Russian/Ukrainian/Japanese/Korean packs are pre-seeded in its Docker bundle;
other languages download once on first use.

### 2. Install this plugin (Jellyfin 12.4+)

**Option A — Jellyfin plugin repository (recommended):**

1. Jellyfin **Dashboard → Plugins → Manage Repositories**, add:
   ```
   https://raw.githubusercontent.com/aobozhang/whisper-subs/main/jellyfin-repo/manifest.json
   ```
2. **Catalog → WhisperSubs → Install**, then restart Jellyfin. The log shows
   `Loaded plugin: "WhisperSubs" "4.19.1.0"`.

**Option B — manual install:**

1. Download `WhisperSubs-4.19.1.0-zh.2.zip` from the
   [release page](https://github.com/aobozhang/whisper-subs/releases/tag/v4.19.1.0-zh.2).
2. Extract `WhisperSubs.dll` and `meta.json` into `<jellyfin config>/plugins/WhisperSubs/`
   (Docker: `/config/plugins/WhisperSubs/`; Linux package: `/var/lib/jellyfin/plugins/WhisperSubs/`).
3. Restart Jellyfin.

### 3. Configure WhisperSubs (Dashboard → Plugins → WhisperSubs)

The settings page also shows this checklist in Chinese under **快速指引：用 tinyasr-server 自动生成原文 + 中文字幕**.
**Leave the “Connect an akou server” panel at the top blank** — it is for akou/Qwen3-ASR servers only.

**Worker Pool**
- Turn **Also use this server as a worker** off (the Jellyfin host does not transcribe or detect
  languages; untagged audio is detected through this worker's `verbose_json` reply). Leave the
  whole “Transcribe on this server instead” section unconfigured.
- Add one worker row:
  - **Endpoint URL**: `http://<host>:12017` — base URL only, **no `/v1` suffix**
  - **API key**: the server's `WHISPER_API_KEY`
  - **Model**: `tinyasr` (higher-quality beam) or `tinyasr-fast` (faster)
  - **Max concurrency**: `1` · **Cost weight**: `0` · **Max upload size (MB)**: `0`
  - **Upload format**: `WAV` (the server decodes WAV natively; FLAC/Opus need the server's
    Docker image built with `--build-arg WITH_FFMPEG=1`)
  - **Dialect**: `OpenAI-compatible`
  - **Translation targets**: `en, zh` — `en` is required so the plugin knows the pool can
    translate; `zh` is the fork's worker-only target
- Press **Test**; expect `Endpoint is reachable and accepted the audio, but the silent probe
  produced no cues` — that is a pass (the probe is silence, so there are no cues).

**Automation**
- Enable **Enable Auto-Generation** and select the **Libraries** to sweep.
- Turn **Skip media that already has subtitles** off: with it on, a title that already has an
  English (or any) subtitle is skipped entirely and never gets a Chinese one.
- Enable **Also create an English subtitle when a title has none** (required for the extra
  translation targets to run in the nightly sweep; English-audio titles skip the English pass).
- Under **Translation → More target languages (experimental)**, tick **Chinese (zh)**.
- Set the schedule: **Dashboard → Scheduled Tasks → *WhisperSubs: Generate Subtitles*** (ships
  with a daily 02:00 trigger plus a startup trigger; adjust to taste, e.g. daily at 03:00).

The sweep writes `Movie.zh.WhisperSubs.translated.srt` next to the media file for any source
language (plus `Movie.en.WhisperSubs.srt` and the original-language subtitle where applicable);
Jellyfin picks them up on the refresh that follows.

### How the Chinese pass works

1. Original subtitle: `POST /v1/audio/transcriptions` with `model`, `response_format=srt`,
   `language=<source>`.
2. Chinese subtitle: the same endpoint with `language=<source>` and **`target_language=zh`**;
   `tinyasr-server` transcribes the audio and translates the cues through its LLM, keeping the
   original timings.
3. Untagged audio: the plugin sends a 30-second probe to `POST /v1/audio/transcriptions` with
   `response_format=verbose_json` and no `language`; tinyasr-server answers with the detected
   `language` (plain ISO code, e.g. `zh`, `ja`). The original subtitle is named after that
   detected language (`.xx.WhisperSubs.srt`).
4. A worker-only target such as `zh` translates any source language (tagged, probed, or left
   `auto` for the server to detect); the source audio track is selected by that language. Canary
   targets (`nl`, `de`, …) still require English audio and are still rejected on
   `OpenAI-compatible` rows. English translation still uses
   `POST /v1/audio/translations` (tinyasr-server also implements it for any language, and skips
   the LLM when the audio is already English).

### Build and test from source

Requires .NET 9 SDK:

```bash
dotnet build -c Release WhisperSubs.csproj
dotnet test WhisperSubs.Tests/WhisperSubs.Tests.csproj   # 2734 tests, incl. WorkerOnlyTargetTests
```

Built and verified against Jellyfin 12.4.0 (`jellyfin/jellyfin:12.4`): assembly load, plugin
registration, client-script injection and the scheduled task all start cleanly.

---

## Upstream WhisperSubs

*(Original upstream README follows. Upstream project: <https://github.com/GeiserX/whisper-subs>.)*

## Features

- A title with no subtitles gets one in the language of its audio, saved next to the file as `Movie.es.WhisperSubs.srt`, and the title is refreshed at once so the player offers the track right away.
- A film in a language you do not speak gets an English subtitle too; English audio can also get subtitles in 24 European languages (Canary, experimental).
- A film with a few lines of foreign dialogue gets a forced subtitle that covers only those lines.
- A title you ask for jumps ahead of the nightly sweep. Your users can ask too, and a request costs no CPU until you approve it.
- **Subtitles** and **Translate into...** sit on the page of every film, episode, season and series; a live banner on the settings page shows the current title, the phase and the queue.
- The engine and a model download from the settings page on Linux (macOS and Windows servers install `whisper-cli` themselves), and a GPU is used when there is one: CUDA, Vulkan or ROCm.
- One switch swaps the transcription model for Qwen3-ASR 1.7B (experimental), run through CrispASR; detection and English translation stay on Whisper.
- Transcription can spread across your own workers or a hosted endpoint, free workers first.
- An interrupted job resumes from its last timestamp, and the daily sweep skips what it already checked.
- Music libraries can get `.lrc` lyrics (experimental), and vocal separation can clean noisy audio before transcription (optional).

## Quick start

1. Start an akou server next to Jellyfin, fetch its Qwen3-ASR model and make a key for the plugin:

   ```bash
   docker network create akou-net
   docker network connect akou-net jellyfin   # your Jellyfin container's name
   docker run -d --name akou --network akou-net -e AKOU_BEHIND_PROXY=true \
     -v akou-data:/data -v akou-models:/models drumsergio/akou:1.2.4
   docker exec akou akou models pull best
   docker exec akou akou keys create --name whisper-subs --scope jobs
   ```

   akou refuses to start on a container's open address unless `AKOU_BEHIND_PROXY=true` says something else guards it. Here nothing publishes the port, so only containers on `akou-net` reach it.

2. In Jellyfin, go to **Dashboard** > **Plugins** > **Manage Repositories** and add `https://geiserx.github.io/whisper-subs/manifest.json`.
3. Back in **Plugins**, install **WhisperSubs** from **Available** and restart Jellyfin.
4. Open **Dashboard** > **Plugins** > **WhisperSubs**. Under **Connect an akou server**, enter the URL (`http://akou:8476`, the container's name on the shared network) and the `ak_` key, press **Test**, then **Save**. Then press **Subtitles** on any title's page.

A few minutes later the player offers a subtitle track named **WhisperSubs**, and `<title>.<lang>.WhisperSubs.srt` sits next to the media file. akou covers 30 languages, names the language of untagged titles and, from the akou release with its translate task, makes the English translation too. Forced subtitles and the other languages need the local Whisper engine, and so does English translation with an older akou: open **Transcribe on this server instead** on the same page to download it, or skip akou and use that engine alone, as the [setup guide](https://geiserx.github.io/whisper-subs/docs/setup/) explains; on a macOS or Windows server you install `whisper-cli` yourself and set its path. It runs on Jellyfin 10.11 and 12.1, with or without a GPU.

## Documentation

Everything past this page lives at **[geiserx.github.io/whisper-subs](https://geiserx.github.io/whisper-subs/)**.

- [Setup guide](https://geiserx.github.io/whisper-subs/docs/setup/): the engine and model downloads, container libraries, GPU passthrough, vocal separation
- [Choosing a binary variant](https://geiserx.github.io/whisper-subs/choosing-a-variant/): which of the seven builds your CPU and GPU can run, exit code 132
- [Platform-specific installs](https://geiserx.github.io/whisper-subs/install-topologies/): TrueNAS SCALE, Proxmox LXC, Synology DSM, unRAID, Docker Compose
- [Settings reference](https://geiserx.github.io/whisper-subs/configuration/): every setting, what it does, its default
- [Remote workers](https://geiserx.github.io/whisper-subs/remote-workers/): the worker pool, the worker container, Groq, OpenAI or OpenRouter as a backend
- [Diagnostics](https://geiserx.github.io/whisper-subs/diagnostics/): the status and queue endpoints, API keys, what a useful bug report contains
- [Limitations](https://geiserx.github.io/whisper-subs/limitations/): what it cannot do, and why
- [Features in detail](https://geiserx.github.io/whisper-subs/features/): output files, subtitle modes, user requests, models, the in-page button
- [API and internals](https://geiserx.github.io/whisper-subs/api-and-internals/): the REST endpoints and how a subtitle gets made

Planned work is in [ROADMAP.md](ROADMAP.md).

## Related projects

- [smart-covers](https://github.com/GeiserX/smart-covers): cover extraction for books, audiobooks, comics, magazines and music libraries, with online fallback
- [quality-gate](https://github.com/GeiserX/quality-gate): restrict users to specific media versions based on configurable path-based policies
- [quality-gate-encoder](https://github.com/GeiserX/quality-gate-encoder) (formerly jellyfin-encoder): automatic 720p HEVC, H.264 or AV1 copies with hardware acceleration
- [jellyfin-telegram-channel-sync](https://github.com/GeiserX/jellyfin-telegram-channel-sync): sync Jellyfin access with Telegram channel membership

## Useful tools & discounts

If you are clearing a large subtitle backlog or hosting Jellyfin, these tools and discounts pair well with WhisperSubs:

- **[Vast.ai](https://cloud.vast.ai/?ref_id=452772)** — hourly GPUs for fast batch transcription with a remote Whisper worker.
- **[Hostinger VPS](https://www.hostinger.com/vps-hosting?REFERRALCODE=ZETQINFOOMAB)** — a server for Jellyfin and a WhisperSubs worker; **up to 20% off** your first 12+ month plan (code `ZETQINFOOMAB`).
- **[Unraid](https://unraid.net/pricing?via=b4de8c)** — NAS and Docker/VM OS to run Jellyfin and a WhisperSubs worker on your own homelab server; [Platform-specific installs](https://geiserx.github.io/whisper-subs/install-topologies/#unraid) covers the Unraid setup.
- **[CashPilot](https://github.com/GeiserX/CashPilot)** — another project by the same author: a self-hosted dashboard that puts idle homelab hardware to work.
- More tools and discounts across GeiserX projects: **[geiserx.github.io/referrals](https://geiserx.github.io/referrals/)**, and the [Tools & Discounts page](https://geiserx.github.io/whisper-subs/tools/) has the details.

<sub>Some links above may be affiliate links — if you use them, the author may earn a small commission at no extra cost to you, which helps keep WhisperSubs maintained. Direct support: [GitHub Sponsors](https://github.com/sponsors/geiserx) · [Buy Me a Coffee](https://www.buymeacoffee.com/geiser).</sub>

## License

[GPL-3.0-or-later](LICENSE). Supported by yskaa001.

This fork keeps the upstream license and attribution. All fork modifications (worker-only `zh`
translation target, `target_language` request field, Jellyfin 12.4 packaging) are released under
the same GPL-3.0-or-later license; see [FORK.md](FORK.md).
