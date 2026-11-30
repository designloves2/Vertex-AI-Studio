using System.Text;
using System.Text.RegularExpressions;

namespace ImageStudio.Core;

/// <summary>
/// Turns a failed generation into (1) a one-line reason the user can act on and (2) a technical detail
/// block (status, server message, request settings, recent proxy log) shown under "자세히".
/// </summary>
public static class FailureReport
{
    public sealed record Report(string Reason, string Detail);

    static readonly Regex SafetyWords = new(
        @"safety|blocked|block_reason|prohibited|image_safety|recitation|responsible ai|harm_category|policy|person generation|celebrity",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static Report Build(Exception e, string model, string settingsLabel, IReadOnlyList<string>? proxyLog)
    {
        var pe = e as ProxyException;
        var msg = e.Message ?? "";
        var reason = Classify(e, pe, msg);

        var d = new StringBuilder();
        d.AppendLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} · {model} · {settingsLabel}");
        if (pe != null)
            d.AppendLine(pe.ProxyDown ? "HTTP: -- (proxy unreachable)" : $"HTTP {pe.StatusCode}");
        d.AppendLine($"{e.GetType().Name}: {msg}");
        if (pe?.RawBody is { Length: > 0 } raw && raw != msg)
            d.AppendLine("Response: " + (raw.Length > 2000 ? raw[..2000] + "…" : raw));
        if (e.InnerException is { } inner) d.AppendLine("Inner: " + inner.Message);

        var tail = proxyLog?.Where(l => !string.IsNullOrWhiteSpace(l)).TakeLast(15).ToList();
        if (tail is { Count: > 0 })
        {
            d.AppendLine();
            d.AppendLine("Proxy log:");
            foreach (var l in tail) d.AppendLine("  " + (l.Length > 400 ? l[..400] + "…" : l));
        }
        return new Report(reason, d.ToString().TrimEnd());
    }

    static string Classify(Exception e, ProxyException? pe, string msg)
    {
        if (e.GetType().Name == "SqliteException")
            return L.F("로컬 대화 DB 오류: {0}", msg);
        if (pe == null)
            return msg;
        if (pe.ProxyDown)
            return L.T("내장 프록시에 연결할 수 없습니다. 설정 › 내장 프록시에서 상태를 확인하고 재시작하세요.");

        var server = string.IsNullOrWhiteSpace(msg) ? "" : msg.Trim();
        switch (pe.StatusCode)
        {
            case 400 when SafetyWords.IsMatch(server):
                return L.F("안전 정책으로 차단되었습니다. 프롬프트나 참조 이미지를 바꿔 보세요. (모델 응답: {0})", server);
            case 400 when server.Contains("no image", StringComparison.OrdinalIgnoreCase)
                       || server.Contains("이미지를 반환하지", StringComparison.Ordinal):
                return L.T("모델이 이미지를 만들지 않았습니다. 요청을 더 구체적으로 바꾸거나 다시 시도하세요.");
            case 400:
                // Model-written explanation (e.g. a refusal) comes through as the message itself.
                return L.F("요청이 거절되었습니다: {0}", server);
            case 401:
                return L.T("Google 인증이 만료되었습니다. 설정 › 내장 프록시 › Google 계정 설정을 다시 실행하세요.");
            case 403:
                return L.F("권한이 없거나 Vertex AI API가 꺼져 있습니다. Google 계정 설정을 다시 실행하세요. ({0})", server);
            case 404:
                return L.F("이 모델을 이 프로젝트·리전에서 쓸 수 없습니다. 다른 모델이나 리전을 고르세요. ({0})", server);
            case 408:
                return L.T("응답 시간이 초과되었습니다. 2K/4K는 2분 이상 걸릴 수 있으니 요청 타임아웃을 늘리거나 다시 시도하세요.");
            case 413:
                return L.T("요청이 너무 큽니다. 기록에 포함할 이미지 수를 줄이거나 /compact로 압축하세요.");
            case 429:
                return L.T("Vertex 사용량 한도 또는 일시적인 용량 부족(429)입니다. 같은 프로젝트를 여러 PC에서 함께 쓰면 한도를 나눠 씁니다. 잠시 후 다시 시도하세요.");
            case >= 500:
                return L.F("Vertex 또는 프록시 서버 오류({0})입니다. 잠시 후 다시 시도하세요. ({1})", pe.StatusCode, server);
            default:
                return server.Length > 0 ? server : L.F("알 수 없는 오류 ({0})", pe.StatusCode);
        }
    }
}
