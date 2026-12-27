using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

using Hexa.NET.ImGui;
using Hexa.NET.ImGui.Backends;
using Hexa.NET.ImGui.Backends.D3D11;
using Hexa.NET.ImGui.Backends.Vulkan;

var version = args[0];
var work = args[1];
var native = NativeLibrary.Load(Path.Combine(AppContext.BaseDirectory, "cimgui.dll"));
var count = 0;
foreach (var project in new[] { "Hexa.NET.ImGui", "Hexa.NET.ImGui.Backends" })
{
    var table = File.ReadAllText(Path.Combine(work, "source", project, "Generated", "FunctionTable.cs"));
    var functions = Regex.Matches(table, """funcTable\.Load\(\d+, "([^"]+)"\)""");
    if (functions.Count is 0)
    {
        throw new InvalidDataException($"Empty function table for {project}.");
    }

    foreach (Match function in functions)
    {
        NativeLibrary.GetExport(native, function.Groups[1].Value);
        count++;
    }
}

Console.WriteLine($"Verified {count} native bindings.");
var layout = File.ReadLines(Path.Combine(work, "layout.txt")).Select(line => line.Split(' ')).ToDictionary(parts => parts[0], parts => int.Parse(parts[1]));
var errors = new List<string>();

void Check(string key, int value)
{
    var expected = layout[key];
    if (expected != value)
    {
        errors.Add($"{key}: native {expected}, managed {value}");
    }
}

unsafe
{
    Check(nameof(ImGuiIO), sizeof(ImGuiIO));
    Check(nameof(ImGuiStyle), sizeof(ImGuiStyle));
    Check(nameof(ImDrawVert), sizeof(ImDrawVert));
    Check(nameof(ImDrawCmd), sizeof(ImDrawCmd));
    Check(nameof(ImDrawList), sizeof(ImDrawList));
    Check(nameof(ImDrawData), sizeof(ImDrawData));
    Check(nameof(ImFont), sizeof(ImFont));
    Check(nameof(ImFontAtlas), sizeof(ImFontAtlas));
    Check(nameof(ImTextureData), sizeof(ImTextureData));
    Check(nameof(ImGuiImplDX11RenderState), sizeof(ImGuiImplDX11RenderState));
    Check(nameof(ImGuiImplVulkanRenderState), sizeof(ImGuiImplVulkanRenderState));
    Check(nameof(ImGuiImplVulkanPipelineInfo), sizeof(ImGuiImplVulkanPipelineInfo));
    Check(nameof(ImGuiImplVulkanInitInfo), sizeof(ImGuiImplVulkanInitInfo));

    ImGuiIO io = default;
    ImGuiImplVulkanInitInfo info = default;
    Check("ImGuiIO.Fonts", (int)((byte*)&io.Fonts - (byte*)&io));
    Check("ImGuiIO.DisplaySize", (int)((byte*)&io.DisplaySize - (byte*)&io));
    Check("ImGuiImplVulkanInitInfo.PipelineInfoMain", (int)((byte*)&info.PipelineInfoMain - (byte*)&info));
    Check("ImGuiImplVulkanInitInfo.Allocator", (int)((byte*)&info.Allocator - (byte*)&info));
    Check("ImGuiImplVulkanInitInfo.CustomShaderVertCreateInfo", (int)((byte*)&info.CustomShaderVertCreateInfo - (byte*)&info));

    if (errors.Count > 0)
    {
        throw new InvalidDataException(string.Join(Environment.NewLine, errors));
    }

    var actual = ImGui.GetVersionS();
    if (actual != version)
    {
        throw new InvalidOperationException($"Expected {version}, loaded {actual}.");
    }

    var context = ImGui.CreateContext();
    try
    {
        if (ImGuiImpl.GetCurrentContext().Handle != context.Handle)
        {
            throw new InvalidOperationException("The backends do not share the core context.");
        }

        var state = ImGui.GetIO().Handle;
        state->IniFilename = null;
        state->DisplaySize = new(800, 600);
        state->ConfigFlags |= ImGuiConfigFlags.DockingEnable;
        state->BackendFlags |= ImGuiBackendFlags.RendererHasTextures;
        for (var i = 0; i < 2; i++)
        {
            ImGui.NewFrame();
            ImGui.Begin("Test"u8);
            ImGui.TextUnformatted("Hello, 世界"u8);
            ImGui.End();
            ImGui.Render();
        }

        if (ImGui.GetDrawData().Handle->TotalVtxCount <= 0)
        {
            throw new InvalidOperationException("No draw vertices generated.");
        }
    }
    finally
    {
        ImGui.DestroyContext(context);
    }
}

Console.WriteLine($"Dear ImGui {version} passed ABI and frame checks.");
