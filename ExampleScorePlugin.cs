namespace SNNF.BQ.Plugins.Scoring;

/// <summary>
/// Rename / replace this with your actual plugin implementation.
/// </summary>
public class ExampleScoringPlugin : ScoringPluginBase
{
    public override string PluginName => "ExampleScoringPlugin";
    public override string ClassName => typeof(ExampleScoringPlugin).FullName;

    protected override void RunPlugin()
    {
        // All fields already loaded into Result by the base class.
        // Add your scoring / decision logic here.

        // Example: override Decision if Score is suspiciously empty
        if (string.IsNullOrEmpty(Result.Decision) && string.IsNullOrEmpty(Result.Score))
        {
            Result.Decision = "MANUAL_REVIEW";
        }
    }
}
