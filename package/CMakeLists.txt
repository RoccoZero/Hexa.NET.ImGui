cmake_minimum_required(VERSION 3.24)
project(RoccoZeroImGui LANGUAGES C CXX)

if(NOT MSVC OR NOT CMAKE_SIZEOF_VOID_P EQUAL 8)
    message(FATAL_ERROR "Use the x64 MSVC toolchain.")
endif()

set(CMAKE_MSVC_RUNTIME_LIBRARY MultiThreaded)
set(BUILD_SHARED_LIBS OFF)
foreach(feature ZLIB BZIP2 PNG HARFBUZZ BROTLI)
    set(FT_DISABLE_${feature} ON CACHE BOOL "")
endforeach()
add_subdirectory("${WORK}/freetype" freetype EXCLUDE_FROM_ALL)

set(core "${WORK}/core")
set(imgui "${core}/imgui")
add_library(cimgui SHARED
    ${core}/cimgui.cpp
    ${imgui}/imgui.cpp
    ${imgui}/imgui_demo.cpp
    ${imgui}/imgui_draw.cpp
    ${imgui}/imgui_widgets.cpp
    ${imgui}/imgui_tables.cpp
    ${imgui}/misc/freetype/imgui_freetype.cpp
    ${imgui}/backends/imgui_impl_win32.cpp
    ${imgui}/backends/imgui_impl_dx11.cpp
    ${imgui}/backends/imgui_impl_vulkan.cpp
    ${IMPL}/src/cimgui_impl_win32.cpp
    ${IMPL}/src/cimgui_impl_dx11.cpp
    ${IMPL}/src/cimgui_impl_vulkan.cpp
    RenderState.cpp)
target_include_directories(cimgui PRIVATE "${imgui}" "${IMPL}/include" "${WORK}/vulkan/include")
target_compile_features(cimgui PRIVATE cxx_std_17)
target_compile_options(cimgui PRIVATE /MP /utf-8)
target_compile_definitions(cimgui PRIVATE IMGUI_USE_WCHAR32 IMGUI_ENABLE_FREETYPE IMGUI_ENABLE_STB_TRUETYPE
    IMGUI_DISABLE_OBSOLETE_FUNCTIONS CIMGUI_VARGS0 CIMGUI_USE_WIN32 CIMGUI_USE_D3D11 CIMGUI_USE_VULKAN)

# Only Vulkan applications need the system Vulkan loader.
add_custom_command(OUTPUT "${CMAKE_CURRENT_BINARY_DIR}/vulkan-1.lib"
    COMMAND "${CMAKE_AR}" /nologo /machine:x64 "/def:${WORK}/loader/loader/vulkan-1.def" /out:vulkan-1.lib
    DEPENDS "${WORK}/loader/loader/vulkan-1.def" VERBATIM)
add_custom_target(vulkan_import DEPENDS "${CMAKE_CURRENT_BINARY_DIR}/vulkan-1.lib")
add_dependencies(cimgui vulkan_import)
target_link_libraries(cimgui PRIVATE freetype d3d11 dxgi d3dcompiler dwmapi delayimp "${CMAKE_CURRENT_BINARY_DIR}/vulkan-1.lib")
target_link_options(cimgui PRIVATE /DELAYLOAD:vulkan-1.dll)

add_executable(abi Abi.cpp)
target_include_directories(abi PRIVATE "${imgui}" "${WORK}/vulkan/include")
target_compile_definitions(abi PRIVATE $<TARGET_PROPERTY:cimgui,COMPILE_DEFINITIONS>)
target_compile_options(abi PRIVATE /utf-8)
