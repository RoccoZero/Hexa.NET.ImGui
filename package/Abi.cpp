#include "imgui.h"
#include "imgui_internal.h"
#include "backends/imgui_impl_vulkan.h"
#include "backends/imgui_impl_dx11.h"
#include <cstdio>
#include <cstddef>

#define SIZE(type, managed) std::printf(#managed " %zu\n", sizeof(type))
#define FIELD(type, managed, field) std::printf(#managed "." #field " %zu\n", offsetof(type, field))

int main()
{
    SIZE(ImGuiIO, ImGuiIO);
    SIZE(ImGuiStyle, ImGuiStyle);
    SIZE(ImDrawVert, ImDrawVert);
    SIZE(ImDrawCmd, ImDrawCmd);
    SIZE(ImDrawList, ImDrawList);
    SIZE(ImDrawData, ImDrawData);
    SIZE(ImFont, ImFont);
    SIZE(ImFontAtlas, ImFontAtlas);
    SIZE(ImTextureData, ImTextureData);
    SIZE(ImGui_ImplDX11_RenderState, ImGuiImplDX11RenderState);
    SIZE(ImGui_ImplVulkan_RenderState, ImGuiImplVulkanRenderState);
    SIZE(ImGui_ImplVulkan_PipelineInfo, ImGuiImplVulkanPipelineInfo);
    SIZE(ImGui_ImplVulkan_InitInfo, ImGuiImplVulkanInitInfo);
    FIELD(ImGuiIO, ImGuiIO, Fonts);
    FIELD(ImGuiIO, ImGuiIO, DisplaySize);
    FIELD(ImGui_ImplVulkan_InitInfo, ImGuiImplVulkanInitInfo, PipelineInfoMain);
    FIELD(ImGui_ImplVulkan_InitInfo, ImGuiImplVulkanInitInfo, Allocator);
    FIELD(ImGui_ImplVulkan_InitInfo, ImGuiImplVulkanInitInfo, CustomShaderVertCreateInfo);
}
