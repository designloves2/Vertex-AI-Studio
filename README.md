# Vertex AI Studio (Image)

Google Vertex AI 이미지 모델(Nano Banana 계열)로 대화하듯 이미지를 만들고 이어서 수정하는 Windows 앱입니다.\
A Windows app for creating and iteratively editing images in a chat with Google Vertex AI image models (the Nano Banana family).

[Vertex OpenAI Proxy](https://github.com/designloves2/vertex-openai-proxy)가 내장되어 있어, 별도 프로그램 없이 Google 계정 로그인만으로 바로 사용할 수 있습니다.\
[Vertex OpenAI Proxy](https://github.com/designloves2/vertex-openai-proxy) is built in, so signing in with your Google account is all it takes — no separate server to run.

![메인 화면 / Main window](docs/screenshots/maximized.png)

## 두 가지 앱 / Two apps

| 앱 / App | 내용 / Contents | 설치 파일 / Installer |
|---|---|---|
| **Vertex AI Studio Lookbook** | 이미지 생성 + 룩북 생성<br>Image generation + lookbook | `VertexAIStudioLookbook-lookbook-Setup.exe` |
| **Vertex AI Studio** | 이미지 생성 전용<br>Image generation only | `VertexAIStudioApp-win-Setup.exe` |

두 앱은 설치 폴더와 업데이트 채널이 따로이고, 대화 기록과 설정은 함께 씁니다.\
The two apps have their own install folder and update channel, and share conversations and settings.

두 앱을 동시에 실행할 수 있도록 룩북 앱의 내장 프록시는 설정한 포트 + 1(기본 3002)을 씁니다.\
So both can run at once, the lookbook app's embedded proxy uses the configured port + 1 (3002 by default).

## 설치 / Install

1. [최신 릴리즈](https://github.com/designloves2/Vertex-AI-Studio/releases/latest)에서 쓰려는 앱의 설치 파일(위 표)을 받아 실행합니다.\
   Download the installer of the app you want (table above) from the [latest release](https://github.com/designloves2/Vertex-AI-Studio/releases/latest) and run it.
   - 코드 서명이 없는 설치 파일이라 SmartScreen 경고가 나오면 **추가 정보 → 실행**을 누릅니다.\
     The installer is not code-signed; if SmartScreen warns, choose **More info → Run anyway**.
   - .NET, Windows App SDK, Node.js 런타임이 함께 들어 있어 따로 설치할 것이 없습니다 (Windows 10 1809 이상 / 11).\
     .NET, the Windows App SDK and the Node.js runtime are bundled, so there is nothing else to install (Windows 10 1809+ / 11).
2. 설치가 끝나면 바탕화면과 시작 메뉴에 **Vertex AI Studio**가 생깁니다.\
   **Vertex AI Studio** appears on the desktop and in the Start menu.
3. 처음 실행하면 **Google 계정으로 시작하기** 화면이 열립니다.\
   On first launch the **Get started with your Google account** page opens.\
   브라우저 창에서 로그인만 하면 나머지는 자동으로 진행됩니다.\
   Sign in in the browser window and everything else runs automatically.

| 단계 / Step | 내용 / What happens |
|---|---|
| 1. Google Cloud CLI | 없으면 사용자 계정에 자동 설치 (관리자 권한 불필요)<br>Installed per user if missing (no admin rights) |
| 2. Google 로그인 / Sign-in | 브라우저에서 로그인 → Application Default Credentials 생성<br>Browser sign-in → Application Default Credentials |
| 3. 프로젝트 / Project | 하나면 자동, 여러 개면 목록에서 선택<br>Picked automatically if there is one, otherwise chosen from a list |
| 4. Vertex AI 권한 / Permission | `roles/aiplatform.user` 확인, 없으면 부여<br>Checked, and granted if missing |
| 5. Vertex AI API | `aiplatform.googleapis.com` 사용 설정<br>Enabled |
| 6. 내장 프록시 / Embedded proxy | `127.0.0.1:3001`에서 실행<br>Started on `127.0.0.1:3001` |

- 결제 계정이 연결된 Google Cloud 프로젝트가 필요합니다.\
  You need a Google Cloud project with billing enabled.\
  결제나 프로젝트가 없으면 설정 화면이 안내합니다.\
  The setup page tells you when billing or a project is missing.
- 기존 Vertex OpenAI Proxy가 설치된 PC라면 그 `.env`의 프로젝트·리전·모델 설정을 처음 실행할 때 자동으로 가져옵니다.\
  On a PC that already has Vertex OpenAI Proxy, its `.env` settings (project, region, model) are imported on first launch.
- 설정을 다시 하려면 ⚙ 설정 › **내장 프록시 · Google 계정** › **Google 계정 설정**을 누릅니다.\
  To run the setup again, go to ⚙ Settings › **Embedded proxy · Google account** › **Google account setup**.

## 주요 기능 / Features

**대화형 생성·수정 / Chat-style generation and editing**
- 대화 기록과 생성 이미지가 저장되어 앱을 다시 켜도, 다음 날에도 이어서 수정합니다.\
  Conversations and images are saved, so you can keep editing after a restart or the next day.
- "더 밝게", "배경만 바꿔줘"처럼 이전 결과를 기준으로 수정합니다.\
  Edit the previous result, e.g. "make it brighter" or "change only the background".
- **이걸로 계속**으로 기준 이미지를 지정합니다.\
  **Continue with this** pins the base image for the next request.
- 참조 이미지는 드래그&드롭, Ctrl+V, 첨부 버튼으로 넣습니다.\
  Add reference images by drag & drop, Ctrl+V or the attach button.
- 이미지마다 저장, 복사, 폴더 열기, 다시 생성을 할 수 있습니다.\
  Each image can be saved, copied, shown in its folder or regenerated.
- 미리보기는 화면에 맞춰 열리고, 휠로 확대·축소, 드래그로 이동, 더블클릭으로 다시 맞춤합니다.\
  The preview opens fit to the window; wheel zooms, drag pans, double-click fits again.

**컨텍스트 관리 / Context management**
- 요청마다 대화 기록을 다시 보내되, 최근 이미지 N장(기본 3)만 실제 이미지로 포함합니다.\
  The conversation is re-sent with every request, with only the latest N images (default 3) inlined.
- `/compact` 명령이나 **압축** 버튼으로 대화를 요약해 컨텍스트를 줄입니다(기준 이미지 2장 유지).\
  `/compact` or the **Compact** button summarises the conversation to shrink the context (the 2 latest images are kept).
- 컨텍스트가 임계치(기본 80%)에 이르면 자동으로 압축합니다.\
  It also compacts automatically when the context reaches a threshold (default 80%).

**프롬프트 인핸스 / Prompt enhance**
- 입력한 프롬프트를 LLM(기본 `gemini-3.7-flash`, 변경 가능)이 상세한 이미지 프롬프트로 다듬어 보냅니다.\
  An LLM (default `gemini-3.7-flash`, configurable) rewrites your prompt into a detailed image prompt before sending.
- 원문과 강화된 프롬프트를 함께 표시합니다.\
  Both the original and the enhanced prompt are shown.

**Vertex 이미지 옵션 / Vertex image options**
- 모델: Nano Banana 2.1 / 2 / 2 lite / Pro 등, `별칭 (모델 ID)`로 표시합니다.\
  Models: Nano Banana 2.1 / 2 / 2 lite / Pro and more, listed as `friendly name (model id)`.
- 출력(이미지+텍스트 / 이미지), 사고 수준(낮음/중간/높음), 미디어 해상도를 고를 수 있습니다.\
  Choose the output (image + text / image only), thinking level (low/medium/high) and media resolution.
- 가로세로 비율 10종(자동=2:3, 1:1, 2:3, 3:2, 3:4, 4:3, 4:5, 5:4, 9:16, 16:9, 21:9), 출력 해상도 1K/2K/4K, PNG/JPEG를 지원합니다.\
  10 aspect ratios (auto = 2:3, 1:1, 2:3, 3:2, 3:4, 4:3, 4:5, 5:4, 9:16, 16:9, 21:9), output resolution 1K/2K/4K and PNG/JPEG are supported.
- 인물 생성(모든 연령 / 성인 / 허용 안 함), 리전, 출력 토큰 한도, 스트리밍을 설정할 수 있습니다.\
  Person generation (all ages / adults / none), region, max output tokens and streaming are configurable.
- 모델이 받아들이지 않는 옵션은 빼고 다시 요청합니다.\
  Options a model rejects are dropped and the request is retried.
- 빠진 옵션은 결과 위에 "적용되지 않은 옵션"으로 알려 줍니다.\
  The dropped options are listed above the result as "options not applied".

**언어 / Language**
- Windows 표시 언어가 한국어면 한국어로, 그 밖에는 영어로 표시됩니다.  The UI is shown in Korean when Windows is set to Korean, and in English otherwise.
- ⚙ 설정 › 앱 › 언어에서 시스템 / 한국어 / English를 직접 고를 수 있습니다(다시 시작 후 적용).  You can pick System / 한국어 / English under ⚙ Settings › App › Language (applies after a restart).

**룩북 생성 모드 / Lookbook mode** (Lookbook 앱 / Lookbook app)
- AI LOOKBOOK STUDIO v8.0의 화면과 촬영 규칙을 옮겼고, 호출은 내장 프록시와 Google 로그인으로 합니다.\
  The screens and shoot rules of AI LOOKBOOK STUDIO v8.0 are ported; calls go through the embedded proxy and Google sign-in.
- 타이틀바의 **이미지 생성 / 룩북 생성**으로 모드를 바꿉니다.\
  Switch modes with **Image / Lookbook** in the title bar.
- 촬영 컷 8종(전신 정면·좌45·우45·뒷면, 상반신·하반신 앞/뒤)을 골라 한 번에 촬영하고, 결과는 항상 같은 순서로 놓입니다.\
  Pick from 8 cuts (full body front/left 45/right 45/back, upper and lower body front/back); results always appear in the same order.
- 에셋 12칸(얼굴, 포즈, 아웃터·상의·하의 앞/뒤, 신발, 악세서리 1~3)에 끌어다 놓거나, `1.jpg`~`12.jpg` 이름의 파일을 일괄 업로드합니다.\
  Fill 12 asset slots (face, pose, outer/top/bottom front and back, shoes, accessories 1–3) by drag & drop, or bulk-upload files named `1.jpg`–`12.jpg`.
- 모델, 비율, 해상도, 동시 생성 수(1/2/4/8), 세션 시드, 스튜디오 단색 또는 배경 이미지, 조명 4종을 설정합니다.\
  Set the model, ratio, resolution, batch size (1/2/4/8), session seed, solid studio color or background image, and 4 lighting presets.
- 결과 카드마다 수정, 재생성(시드 지정), 확인 완료, 설정값 JSON 저장, 이미지 저장을 할 수 있습니다.\
  Each result card offers edit, regenerate (with a seed), approve, save settings as JSON, and save image.
- 결과 PNG에 설정값이 들어 있어 **설정 불러오기**로 같은 설정을 다시 쓸 수 있습니다(원본 룩북 스튜디오 PNG와 호환).\
  Result PNGs carry their settings, so **Load settings** can reuse them (compatible with the original Lookbook Studio PNGs).
- 결과는 `사진\VertexAIStudio\Lookbook\날짜\`에 저장됩니다.\
  Results are saved to `Pictures\VertexAIStudio\Lookbook\date\`.

**화면 / UI**
- 왼쪽 대화 목록과 오른쪽 이미지 설정 패널을 각각 접을 수 있고, 상태를 기억합니다.\
  The conversation list (left) and the image settings panel (right) each fold away, and their state is remembered.
- 상단 드롭다운에서 모델·비율·해상도·형식·인핸스를 바로 바꿀 수 있습니다.\
  Top-bar dropdowns change the model, ratio, resolution, format and enhance directly.
- 상단 드롭다운과 설정 패널의 값은 실시간으로 동기화됩니다.\
  The dropdowns and the settings panel stay in sync in real time.
- 전송 키는 Enter 또는 Ctrl+Enter 중에서 고르고, 다른 키는 줄바꿈이 됩니다.\
  The send key is Enter or Ctrl+Enter; the other one inserts a newline.

![상단 드롭다운과 설정 패널 / Top-bar dropdowns and settings panel](docs/screenshots/chips-sync.png)

## 업데이트와 제거 / Updates and uninstall

- 앱이 시작할 때 GitHub Releases를 확인해 새 버전이 있으면 상단에 알려 줍니다.\
  On start the app checks GitHub Releases and shows a banner when a newer version exists.
- **업데이트 후 재시작**을 누르면 새 버전을 받아 다시 시작합니다.\
  **Update and restart** downloads the new version and relaunches the app.
- ⚙ 설정 › 업데이트에서 자동 확인을 끄거나 바로 확인할 수 있습니다.\
  Under ⚙ Settings › Updates you can turn off the auto-check or check now.
- 제거는 Windows 설정 › 앱에서 합니다.\
  Uninstall from Windows Settings › Apps.
- 대화·이미지·설정(`%LOCALAPPDATA%\VertexAIStudio`)은 제거해도 남습니다.\
  Conversations, images and settings (`%LOCALAPPDATA%\VertexAIStudio`) are kept after uninstalling.

## 데이터 위치 / Where data lives

| 위치 / Location | 내용 / Contents |
|---|---|
| `%LOCALAPPDATA%\VertexAIStudio\studio.db` | 대화·메시지 (SQLite)<br>Conversations and messages (SQLite) |
| `%LOCALAPPDATA%\VertexAIStudio\images\` | 받은 원본 이미지 (재인코딩 없음)<br>Original images as received (never re-encoded) |
| `%LOCALAPPDATA%\VertexAIStudio\settings.json` | 앱 설정<br>App settings |
| `사진\VertexAIStudio\` / `Pictures\VertexAIStudio\` | 출력 형식으로 저장한 결과 (변경 가능)<br>Results saved in the chosen format (configurable) |
| `%APPDATA%\gcloud\application_default_credentials.json` | Google 로그인 정보 (gcloud ADC)<br>Google sign-in (gcloud ADC) |
| `%LOCALAPPDATA%\VertexAIStudioApp\` | 설치된 앱 (제거 시 삭제)<br>Installed app (removed on uninstall) |

## 개발 / Development

- .NET 8 SDK, WinUI 3 (Windows App SDK 1.6), unpackaged + self-contained, Velopack(설치·업데이트).\
  .NET 8 SDK, WinUI 3 (Windows App SDK 1.6), unpackaged + self-contained, Velopack (install and update).
- `src/ImageStudio.Core`: UI 없는 로직(프록시 클라이언트, SQLite 저장소, 기록 구성, `/compact`, 내장 프록시 실행, Google 설정)입니다.\
  `src/ImageStudio.Core`: UI-free logic (proxy client, SQLite store, history builder, `/compact`, embedded proxy host, Google setup).
- `src/ImageStudio.App`: WinUI 3 앱입니다.\
  `src/ImageStudio.App`: the WinUI 3 app.
- `tests/ImageStudio.Tests`: xUnit 테스트입니다 (`dotnet test tests/ImageStudio.Tests`).\
  `tests/ImageStudio.Tests`: xUnit tests (`dotnet test tests/ImageStudio.Tests`).
- `proxy/`: 내장 프록시로, vertex-openai-proxy의 `index.js` 사본입니다(`UPSTREAM_COMMIT`에 기준 커밋).\
  `proxy/`: the embedded proxy, a copy of vertex-openai-proxy's `index.js` (`UPSTREAM_COMMIT` records the source commit).
  - 개발 실행 전에 `proxy` 폴더에서 `npm ci`를 한 번 실행합니다(node는 PATH에서 찾음).\
    Run `npm ci` in `proxy` once before a dev run (node is taken from PATH).
  - 갱신은 `.\proxy\sync-from-upstream.ps1 [-Upstream <프록시 저장소 경로>]`로 합니다.\
    Refresh it with `.\proxy\sync-from-upstream.ps1 [-Upstream <proxy repo path>]`.

## 릴리즈 / Release

1. `src/ImageStudio.App/ImageStudio.App.csproj`의 `<Version>`을 올립니다.\
   Bump `<Version>` in `src/ImageStudio.App/ImageStudio.App.csproj`.
2. `.\release.ps1 -Publish`를 실행합니다.\
   Run `.\release.ps1 -Publish`.\
   테스트 → 게시 → 내장 프록시(+node.exe) 포함 → Velopack 설치 파일·델타 패키지 생성 → GitHub 릴리즈 `v<버전>` 업로드 순서로 진행합니다.\
   It runs tests → publish → bundles the embedded proxy (+ node.exe) → builds the Velopack installer and delta packages → uploads GitHub release `v<version>`.
   - 필요: Node.js, `dotnet tool install -g vpk --version 1.2.161`, `gh auth login`.\
     Requires Node.js, `dotnet tool install -g vpk --version 1.2.161` and `gh auth login`.
   - `-Publish` 없이 실행하면 `artifacts\releases`에 설치 파일만 만듭니다.\
     Without `-Publish` it only builds the installer into `artifacts\releases`.

설치 폴더(`%LOCALAPPDATA%\VertexAIStudioApp`)는 제거할 때 지워지므로 데이터 폴더와 이름이 달라야 합니다.\
The install folder (`%LOCALAPPDATA%\VertexAIStudioApp`) is deleted on uninstall, so it must differ from the data folder.

## 라이선스 / License

이 프로젝트는 [GNU General Public License v3.0](LICENSE)으로 배포됩니다.This project is licensed under the [GNU General Public License v3.0](LICENSE).

수정한 버전을 배포할 때는 소스 코드도 같은 GPL-3.0으로 공개해야 합니다.If you distribute a modified version, its source code must also be released under GPL-3.0.

내장 프록시(`proxy/`)는 원본 저장소의 MIT 라이선스(`proxy/LICENSE`)를 따르며, 그 고지를 유지합니다.The embedded proxy (`proxy/`) keeps its upstream MIT license and notice (`proxy/LICENSE`).

## 개발자 / Developer

TJ.CHOI · [github.com/designloves2](https://github.com/designloves2) · [tj.choi.79@gmail.com](mailto:tj.choi.79@gmail.com)
