namespace Generator.Targets
{
    using HexaGen;
    using HexaGen.BuildSystems;
    using HexaGen.Metadata;
    using HexaGen.Patching;
    using System.Collections.Generic;

    public static class ImGuiBackendsTargetExtensions
    {
        public static BuildSystemBuilder AddImGuiBackends(this BuildSystemBuilder builder)
        {
            builder.AddTarget<ImGuiBackendsTarget>();
            return builder;
        }
    }

    public class ImGuiBackendsTarget : ImGuiBaseTarget
    {
        private const string ImGuiBackendsOutputPath = "../../../../Hexa.NET.ImGui.Backends/Generated";

        private const string CImGuiBackendsHeaders = "backends/include";

        private const string CImGuiBackendsConfig = "backends/generator.json";

        private static readonly string[] Backends = ["D3D11", "Vulkan", "Win32"];

        public override string Name { get; } = "backends";

        public override IReadOnlyList<string> Dependencies { get; } = ["imgui"];

        public override void Execute(BuildContext context)
        {
            var metadata = GetImGuiMetadata(context);

            metadata.CppDefinedFunctions.Clear();

            CsCodeGeneratorMetadata? metadataBackend = new()
            {
                FunctionTable = new() { Entries = [new(0, "igSetCurrentContext"), new(1, "igGetCurrentContext")] },
                Settings = new(),
                WrappedPointers = metadata.WrappedPointers.ToDictionary()
            };

            var headers = Directory.GetFiles(CImGuiBackendsHeaders, "*.h");

            foreach (var lib in Backends)
            {
                GenerateBackend(headers, CImGuiBackendsConfig, ImGuiBackendsOutputPath, metadataBackend, out var libMetadata, lib);
                metadataBackend ??= libMetadata;
            }
        }

        private static void GenerateBackend(string[] headers, string configPath, string output, CsCodeGeneratorMetadata? lib, out CsCodeGeneratorMetadata metadata, string name)
        {
            string originalNamespace = string.Empty;
            var originalOutput = output;
            output = Path.Combine(output, name == "Win32" ? "Windows" : name);

            GeneratorBuilder.Create<ImGuiCodeGenerator>(configPath)
                .WithPrePatch<ImVectorPatch>()
                .WithPrePatch<NamingPatch, string>(name, name =>
                {
                    string ignoreName = name switch
                    {
                        "SDL2" => "ImplSDL2",
                        "SDL3" => "ImplSDL3",
                        "GLFW" => "ImplGlfw",
                        "D3D9" => "ImplDX9",
                        "D3D10" => "ImplDX10",
                        "D3D11" => "ImplDX11",
                        "D3D12" => "ImplDX12",
                        _ => $"Impl{name}"
                    };
                    return new(["CImGui", "ImGui", "ImGuizmo", "ImNodes", "ImPlot", ignoreName], NamingPatchOptions.MultiplePrefixes);
                })
                .WithMacros(builder =>
                    builder.WithPrefix("CIMGUI_USE_")
                        .WithSelector(name, (option, value, cond) => $"{value ?? option}={(cond ? "1" : "0")}", StringComparer.OrdinalIgnoreCase.Equals)
                            .Option("GLFW")
                            .Option("SDL2", ["SDL2", "SDL2Renderer"])
                            .Option("SDL3", ["SDL3", "SDL3Renderer", "SDLGPU3"])
                            .Option("OPENGL2")
                            .Option("OPENGL3")
                            .Option("D3D9")
                            .Option("D3D10")
                            .Option("D3D11")
                            .Option("D3D12")
                            .Option("VULKAN")
                            .Option("WIN32")
                            .Option("METAL")
                            .Option("OSX")
                            .Option("ANDROID")
                )
                .AlterConfig(config =>
                {
                    originalNamespace = config.Namespace;
                    config.Namespace += $".{name}";
                    config.ApiName = $"ImGuiImpl{name}";
                })
                .WithFunctionTableEntires(lib)
                .CopyFromMetadata(lib)
                .Generate([.. headers], output)
                .GetMetadata(out metadata)
                .GetConfig(out var config);

            lib?.Merge(metadata, new() { MergeFunctionTable = true });

            string destPath = Path.Combine(originalOutput, "FunctionTable.cs");
            File.Move(Path.Combine(output, "FunctionTable.cs"), destPath, true);

            string text = File.ReadAllText(destPath);
            text = text.Replace(config.ApiName, "ImGuiImpl").Replace(config.Namespace, originalNamespace);
            File.WriteAllText(destPath, text);
        }
    }
}