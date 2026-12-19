// Fields: glyph, exact aliases, token/phrase fallbacks. All lookups run locally.
public static class Rules
{
    static readonly Dictionary<string, string> Exact = new(StringComparer.Ordinal);
    static readonly Dictionary<string, string> Terms = new(StringComparer.Ordinal);
    static readonly List<(string phrase, string icon)> Chinese = new();
    public static int AliasCount => Exact.Count;
    public static int TermCount => Terms.Count + Chinese.Count;
    public static IEnumerable<string> All => Exact.Values.Distinct();
    public static IEnumerable<string> Names => Exact.Keys;
    static readonly Regex Separators = new("[^a-z0-9一-龥]+", RegexOptions.CultureInvariant);
    static string Key(string value) => Separators.Replace(value.ToLowerInvariant(), " ").Trim();
    static Rules()
    {
        foreach (var line in Catalog.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var fields = line.Trim().Split('|');
            foreach (var alias in fields[1].Split(' ', StringSplitOptions.RemoveEmptyEntries)) Exact.Add(Key(alias), fields[0]);
            foreach (var word in fields[2].Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (word[0] > 127) Chinese.Add((word, fields[0]));
                else Terms.TryAdd(Key(word), fields[0]);
            }
        }
    }
    static string ShortName(string name) => Key(name[(name.LastIndexOfAny([':', '/', '\\']) + 1)..]);
    public static bool Known(string name) => Exact.ContainsKey(ShortName(name));
    public static string Resolve(SkillFile f)
    {
        var name = ShortName(f.Name);
        if (Exact.TryGetValue(name, out var icon)) return icon;
        var title = Match(name);
        if (title.weight > 1) return title.icon;
        var summary = Match(Key(f.Desc[..Math.Min(f.Desc.Length, 1200)]));
        if (summary.weight > 1) return summary.icon;
        var body = Match(Key(f.Body[..Math.Min(f.Body.Length, 1200)]));
        return body.weight > 1 ? body.icon : title.icon ?? summary.icon ?? body.icon ?? "document";
    }
    static (string icon, int weight) Match(string key)
    {
        if (key.Length == 0) return (null, 0);
        var words = key.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string winner = null; int best = 0;
        void Vote(string icon, int weight) { if (weight > best) { winner = icon; best = weight; } }
        for (int i = 0; i < words.Length; i++)
        {
            string word = words[i];
            if (i + 1 < words.Length && Terms.TryGetValue(word + " " + words[i + 1], out var pair)) Vote(pair, 20);
            if (Terms.TryGetValue(word, out var icon)) Vote(icon, word is "skill" or "skills" or "create" or "generate" or "data" or "ai" or "app" or "management" or "analysis" ? 1 : 6);
        }
        if (key.Any(c => c > 127)) foreach (var (phrase, icon) in Chinese) if (key.Contains(phrase, StringComparison.Ordinal)) Vote(icon, 5 + phrase.Length);
        return (winner, best);
    }
    const string Catalog = """
book|literature-review openai-docs deep-wiki remotion-docs|literature bibliography documentation handbook wiki 文献 书籍 文档库
pen|scientific-writing humanizer-zh writing-skills write-page writing-guidelines skill-writer blog-writing-guide copy-edit doc-coauthoring|writing authoring humanizer writing-style rewrite copywriting 写作 润色 改写
chart|matplotlib seaborn statistical-power visualize scientific-visualization timesfm-forecasting artifact-template-market-trends-report|matplotlib seaborn plotly charts plotting plot visualization forecast trends 图表 绘图 可视化
bars|statistical-analysis exploratory-data-analysis artifact-template-experiment-analysis artifact-template-analytics-dashboard statsmodels|statistics analytics statistical regression analysis dashboard 统计 分析 仪表盘
dna|alphagenome genomic-coordinates genomic-intelligence gget geniml gtars pysam primer-design biopython scikit-bio onekgpd zarr-python tiledbvcf|dna rna genome genomics genomic gene sequencing 基因 测序
bulb|brainstorming scientific-brainstorming mktg-ideas hypogenic hypothesis-generation what-if-oracle|brainstorming brainstorm hypothesis ideas concept 头脑风暴 假设 创意
code|aspnet-core code-simplifier claude-api|programming coding code developer software typescript python javascript rust api 编程 代码
search|paper-lookup research-lookup bgpt-paper-search exa-search find-skills scholar-evaluation|lookup search discovery queries find 检索 搜索 查找
gear|match-settings-to-the-task claude-settings-audit|settings setup configure preferences config 设置 配置
layers|vercel-composition-patterns composition-patterns template-creator venue-templates artifact-template-simple-dark-mode artifact-template-simple-light-mode|template templates layers 模板 图层
clock|aeon simpy|time timeseries timeline history temporal 时间 时序
grid|cellxgene-census expo-app-clip|grid matrix catalog 矩阵 网格
document|documents docx doc artifact-template-minimal-letterhead markitdown liteparse|docx word documents document text parse parser 文档
image|imagegen generate-image huggingface-vision-trainer hf-cloud-serving-image-selection|imagegen image images photo illustration picture 图像 图片 照片 插画
sheet|excel-live-control spreadsheets xlsx spreadsheet polars vaex|excel spreadsheet spreadsheets xlsx csv workbook pandas polars 表格 电子表格
slides|scientific-slides presentations slides pptx pptx-posters presentation-creator|slides pptx presentation presentations slideshow powerpoint ppt 幻灯片 演示文稿
pdf|pdf|pdf acrobat
notebook|jupyter-notebook open-notebook labarchive-integration obsidian-markdown notion-knowledge-capture notion-research-documentation|jupyter notebook notebooks ipynb obsidian notion markdown notes 笔记
quote|citation-management pyzotero zotero paperclip paperzilla huggingface-papers|citation citations zotero bibtex references crossref doi 引文 引用 参考文献
pulse|neurokit2 pyhealth nwb-conversion|eeg ecg eda hrv physiology heartbeat 脑电 心电 生理信号
brain|arbor consciousness-council neuropixels-analysis bids scientific-critical-thinking mktg-psych|neural brain neuro neuroscience psychology cognitive 脑科学 神经 心理
microscope|histolab pathml relion omero-integration cellprofiler deepspot-m|microscopy microscope histology imaging 显微 病理
cell|scanpy scvelo scvi-tools anndata flowio flowkit qiime2-amplicon|single-cell cell cells cytometry cellular 细胞
rna|bulk-rnaseq pydeseq2 deeptools mageck pathway-enrichment|rnaseq rna-seq transcriptomics expression 转录组 差异表达
molecule|datamol deepchem rdkit molfeat molecular-dynamics glycoengineering pymatgen rowan|molecular molecule chemistry chemical rdkit compounds 分子 化学
protein|adaptyv esm diffdock tamarind|protein peptide folding docking 蛋白 预测结构
pill|medchem pkpd-modeling pytdc torchdrug depmap|drug pharmacy medicines pharmacology 药物 药理
medical|clinical-decision-support clinical-reports treatment-plans relsa-severity-assessment|clinical treatment health medical patient healthcare 临床 治疗 医疗
scan|pydicom imaging-data-commons pacsomatic screenshot pr-screenshots|dicom radiology screenshot scan mri 截图 医学影像
flask|experimental-design analytical-method-validation benchling-integration ginkgo-cloud-lab protocolsio-integration ab-testing|experiment experimental protocol laboratory science flask 实验
robot|pylabrobot opentrons-integration lab-hardware-cad|robot robotics automation 自动化 机器人
atom|cirq pennylane qiskit qutip|quantum atomic physics 量子 物理
orbit|astropy|astronomy orbit space telescope 天文
wave|fluidsim marine-carbonate-chemistry openpiv|fluid ocean marine waveform 海洋 流体
flame|cantera pycalphad|thermal combustion energy thermodynamics 热力学
battery|pybamm|battery power 电池
tree|phylogenetics etetoolkit|phylogenetic phylogenetics ancestry 进化树
network|networkx torch-geometric arboreto primekg ncats-arax ontology-term-resolution|network knowledge-graph graph ontology graphs 图谱 网络
scatter|umap-learn shap|scatter embedding clustering dimension 聚类 降维
spectrum|matchms pyopenms nmrglue|mass-spectrometry spectroscopy nmr 光谱 质谱
sigma|sympy matlab pymc pymoo uncertainty-and-units|math mathematics algebra calculus formula latex equations 数学 公式
exchange|13c-metabolic-flux cobrapy tellurium nwb-converter|metabolic conversion convert exchange 转换 代谢
map|geomaster geopandas remotion-maps|geospatial geo gis maps map mapping 地图 地理
globe|agent-reach parallel-web sites sites-remix defuddle web-artifacts-builder|web website internet sites browser html 网站 网页 联网
database|database-lookup bioservices lamindb supabase-postgres-best-practices postgres-best-practices supabase azure-cosmos-db-py obsidian-bases|database sql mysql sqlite postgres postgresql mongodb supabase redis 数据库
dataset|datalad polars-bio huggingface-datasets|dataset datasets warehouse data 数据集 数据
chip|optimize-for-gpu huggingface-zerogpu foundry-models|gpu cuda hardware cpu compute 显卡 算力
model|transformers scikit-learn scikit-survival hugging-science pytorch-lightning stable-baselines3 pufferlib hf-mem|machine-learning deep-learning llm ai pytorch tensorflow model models training transformer 模型 机器学习 深度学习
pipeline|nextflow dask artifact-template-sales-pipeline eas-workflows foundry-workflows|pipeline workflow workflows orchestration 流程
diagram|markdown-mermaid-writing scientific-schematics json-canvas artifact-template-system-design cloud-solution-architect|mermaid flowchart architecture diagrams diagram schematic 流程图 架构 示意图
poster|infographics latex-posters|infographic poster posters 海报 信息图
palette|canvas-design algorithmic-art theme-factory brand-guidelines github-primer-brand react-brand|art theme brand colors colour palette 主题 品牌 配色 艺术
design|frontend-design figma figma-create-design-system-rules figma-create-new-file figma-generate-design figma-generate-library figma-implement-design figma-use figma-code-connect-components frontend-design-review web-design-guidelines expo-design-system artifact-template-design-report|figma design ui ux sketch 设计 界面
window|computer-use winui-app huggingface-gradio chatgpt-apps|desktop windows gui winui app 窗口 桌面
terminal|create-statusline cli-creator obsidian-cli hf-cli cf-cli|cli terminal shell command bash powershell 命令行 终端
video|video-understanding remotion-create create-video remotion-best-practices remotion-render remotion-studio remotion-multimedia|video videos remotion ffmpeg movie film 视频 影片
frames|slack-gif-creator expo-animation react-view-transitions remotion-elements|animation gif motion animate transitions 动画 动图
mic|transcribe podcast-generation remotion-captions|transcribe transcription podcast recording subtitles captions whisper 录音 播客 转写 字幕 视频字幕
audio|speech|speech music audio sound tts 音频 音乐 语音
branch|using-git-worktrees finishing-a-development-branch create-branch yeet|git github gitlab branch worktree commit 分支 版本管理
review|receiving-code-review requesting-code-review review-agent code-review gh-review-requests review-loop iterate-pr pr-writer peer-review|review pull-request reviewer 审查 评审
bug|systematic-debugging diagnosing-superpowers find-bugs sentry browse-local-sentry triage-frontend-issues|debugging debug bugs bug errors fix sentry 调试 报错
check|verification-before-completion test-driven-development gh-fix-ci iso-standards-readiness|verification validation ci tests testing check verify 测试 验证
browser|playwright playwright-interactive webapp-testing|playwright selenium chromium puppeteer browser-testing 浏览器
shield|security-best-practices security-ownership-map security-threat-model security-review skill-scanner gha-security-review django-access-review cloudflare-one secret-serialization|security secure privacy threat authentication oauth encryption 安全 隐私
cloud|cloud-desktop runtime cloud-environment-runtime modal dnanexus-integration waypoint-bio latchbio-integration huggingface-spaces hf-cloud-aws-context-discovery cloudflare|cloud aws azure cloudflare gcp hosting 云端 云服务
rocket|cloudflare-deploy netlify-deploy render-deploy vercel-deploy deploy-to-vercel cloudflare-app-bootstrap eas-hosting hf-cloud-sagemaker-deployment-planner|deploy deployment release vercel launch netlify 部署 发布
mobile|react-native-guidelines vercel-react-native-skills expo-native-ui expo-ui expo-dev-client expo-router expo-haptics expo-web-to-native eas-simulator eas-app-stores|expo ios android mobile swift flutter react-native 手机 移动端
react|react-best-practices vercel-react-best-practices react-view-transition expo-dom|react nextjs next-js vue svelte angular frontend 前端
plug|mcp-builder plugin-management agents-sdk copilot-sdk expo-module|mcp integration plugin plugins extension sdk 插件 集成
package|skill-installer migrate-to-codex expo-upgrade remotion-upgrade eas-update|installer install package upgrade update 安装 升级
wand|skill-creator autoskill using-superpowers prompt-optimizer|creator create builder generate prompt skills skill 生成 创建
paw|pets create-pet update-pet hatch-pet|pet pets companion 宠物
agents|dispatching-parallel-agents subagent-driven-development pi-agent foundry-hosted-agents|agent agents subagent multi-agent 智能体
plan|writing-plans executing-plans create-plan linear github-issue-creator pr-link-issue artifact-template-project-tracker notion-spec-to-implementation|plan plans tasks issue project tracker roadmap 计划 任务
calendar|manage-schedules artifact-template-operating-calendar|calendar schedules schedule scheduling reminder 日程 日历 提醒
chat|page-comments gh-address-comments internal-comms notion-meeting-intelligence|comments message slack chat meeting teams discord 消息 会议 评论
mail|cloudflare-email-service cold-email|email mail gmail newsletter 邮件 邮箱
archive|organize-space maintain-space foundry-iq-knowledge-bases deep-wiki-archive|archive organize files folders storage management 归档 整理
money|usfiscaldata research-grants artifact-template-financial-budget artifact-template-investment-committee-memo artifact-template-three-statement-forecast|budget finance financial tax grant payment stripe money 财务 资金 预算
briefcase|market-research-reports artifact-template-business-review artifact-template-operating-review artifact-template-strategy-memorandum sred-project-organizer|business market reports report enterprise 报告 商业 市场
people|artifact-template-team-alignment artifact-template-project-kickoff customer-research|team people customer audience collaboration 团队 用户
target|define-goal seo-audit ai-seo ad-creative product-marketing|seo marketing analytics-audit goals target promotion 推广 营销
gauge|web-perf vercel-optimize workers-profiling django-perf-review huggingface-trackio get-available-resources eas-observe|performance speed optimize optimization profiling monitoring 性能 监控
scales|artifact-template-legal-memorandum folklore-variant-evidence remotion-license|legal compliance law evidence license 法律 法规 合规
box|fictiv sandbox-next sandbox-stable durable-objects|sandbox docker container cad 3d kubernetes 容器 建模
virus|pathogen-variant-surveillance dhdna-profiler|pathogen surveillance virus 病毒
language|translate translation|translation translate language localization i18n 翻译 本地化
school|academy-guide discernment-nudge|education learning lesson course teaching 教育 课程 教学
""";
}
