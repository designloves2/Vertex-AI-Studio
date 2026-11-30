# Local patches to the embedded proxy / 내장 프록시 로컬 수정

`proxy/index.js` is a copy of [vertex-openai-proxy](https://github.com/designloves2/vertex-openai-proxy) (`UPSTREAM_COMMIT`).
`sync-from-upstream.ps1` overwrites it, so re-apply these until upstream has them.\
`proxy/index.js`는 원본 프록시의 사본입니다. `sync-from-upstream.ps1`을 실행하면 덮어써지므로, 원본에 반영될 때까지 아래 수정을 다시 적용하세요.

## 1. finishReason in "no image" errors / 이미지가 없을 때 차단 사유 전달 (2026-11-30)

`generateImages()`: when a Gemini image call returns no image, the error message now starts with the
candidate's `finishReason` + `finishMessage` (or `promptFeedback.blockReason`), e.g.
`IMAGE_SAFETY: Unable to show the generated image. The image was filtered out because it violated Google's Responsible AI practices…`.
Before, the app only received `Model returned no image.` and could not tell the user why.\
이미지가 없을 때 오류 메시지 앞에 `finishReason`과 `finishMessage`(또는 `promptFeedback.blockReason`)를 붙입니다. 이전에는 앱이 `Model returned no image.`만 받아 이유를 보여 줄 수 없었습니다.
