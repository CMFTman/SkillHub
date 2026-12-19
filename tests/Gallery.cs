using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using static StyleKit;

static class Gallery
{
    public static void Audit(Snapshot scan)
    {
        var samples = "aspnet-core chatgpt-apps cli-creator cloudflare-deploy define-goal figma-code-connect-components figma-create-design-system-rules figma-create-new-file figma-generate-design figma-generate-library figma-implement-design figma-use figma gh-address-comments gh-fix-ci hatch-pet jupyter-notebook linear migrate-to-codex netlify-deploy notion-knowledge-capture notion-meeting-intelligence notion-research-documentation notion-spec-to-implementation openai-docs pdf playwright-interactive playwright render-deploy screenshot security-best-practices security-ownership-map security-threat-model sentry speech transcribe vercel-deploy winui-app yeet academy-guide algorithmic-art brand-guidelines canvas-design claude-api discernment-nudge doc-coauthoring docx frontend-design internal-comms mcp-builder pptx skill-creator slack-gif-creator theme-factory web-artifacts-builder webapp-testing xlsx writing-guidelines composition-patterns web-design-guidelines react-view-transitions deploy-to-vercel react-native-guidelines react-best-practices vercel-optimize obsidian-markdown obsidian-bases json-canvas obsidian-cli supabase-postgres-best-practices postgres-best-practices cf-cli cloudflare-one cloudflare-app-bootstrap agents-sdk cloudflare-email-service web-perf workers-profiling sandbox-next sandbox-stable durable-objects expo-app-clip eas-workflows expo-design-system expo-animation eas-hosting expo-native-ui expo-ui expo-dev-client expo-router expo-haptics expo-web-to-native eas-simulator eas-app-stores expo-dom expo-module expo-upgrade eas-update eas-observe huggingface-vision-trainer hf-cloud-serving-image-selection huggingface-papers huggingface-datasets huggingface-zerogpu hf-mem huggingface-gradio hf-cli huggingface-spaces hf-cloud-aws-context-discovery hf-cloud-sagemaker-deployment-planner huggingface-trackio skill-writer blog-writing-guide code-simplifier claude-settings-audit presentation-creator pr-screenshots create-branch code-review gh-review-requests review-loop iterate-pr pr-writer find-bugs browse-local-sentry triage-frontend-issues security-review skill-scanner gha-security-review django-access-review secret-serialization prompt-optimizer pr-link-issue sred-project-organizer django-perf-review remotion-docs remotion-maps remotion-create create-video remotion-best-practices remotion-render remotion-studio remotion-multimedia remotion-elements remotion-captions remotion-upgrade remotion-license deep-wiki azure-cosmos-db-py foundry-models foundry-workflows cloud-solution-architect github-primer-brand react-brand frontend-design-review podcast-generation copilot-sdk foundry-hosted-agents github-issue-creator foundry-iq-knowledge-bases copy-edit mktg-ideas mktg-psych ab-testing cold-email customer-research seo-audit ai-seo ad-creative product-marketing".Split(' ');
        string[] missing = samples.Where(n => !Rules.Known(n)).ToArray();
        if (missing.Length > 0) throw new Exception("Missing " + string.Join(",", missing));
        var local = scan.Files.Select(x => x.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        Console.WriteLine($"Public {samples.Length}, distinct local {local.Length}, public outside local {samples.Except(local, StringComparer.OrdinalIgnoreCase).Count()}, mapped local {local.Count(Rules.Known)}, aliases {Rules.AliasCount}, terms {Rules.TermCount}, glyphs {Rules.All.Count()}, used {scan.Files.Select(Rules.Resolve).Distinct().Count()}");
        Console.WriteLine("Unmapped: " + string.Join(", ", local.Where(n => !Rules.Known(n))));
        var panel = new WrapPanel { Width = 1080, Background = Paper };
        var shapes = new HashSet<string>();
        foreach (var name in Rules.All)
        {
            var icon = (Viewbox)Icon(name, 39);
            var path = (System.Windows.Shapes.Path)((Canvas)icon.Child).Children[0];
            if (!shapes.Add(path.Data.ToString())) throw new Exception("duplicate " + name);
            var cell = new StackPanel { Width = 120, Height = 92 }; icon.Margin = new(0, 13, 0, 7); cell.Children.Add(icon);
            var text = T(name, 14); text.HorizontalAlignment = HorizontalAlignment.Center; cell.Children.Add(text);
            panel.Children.Add(cell);
        }
        var size = new Size(1080, Math.Ceiling(Rules.All.Count() / 9d) * 92);
        panel.Measure(size); panel.Arrange(new Rect(size)); panel.UpdateLayout();
        var bmp = new RenderTargetBitmap(1080, (int)size.Height, 96, 96, PixelFormats.Pbgra32); bmp.Render(panel);
        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bmp)); using var fs = File.Create("../icons.png"); png.Save(fs);
        Console.WriteLine("PASS gallery, distinct geometry");
    }
}
