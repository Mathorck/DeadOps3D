namespace DeadOpsArcade3D.Tests.Tools;

/// <summary>A test that needs the real page in Chrome: only .github/workflows/build.yml can run it, with web-test.mjs</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class WebPageFactAttribute : FactAttribute
{
    /// <summary>Skips the test, unless the page is about to be opened</summary>
    public WebPageFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("DEADOPS_WEB_TEST") != "1") Skip = "Needs the web version in Chrome";
    }
}
