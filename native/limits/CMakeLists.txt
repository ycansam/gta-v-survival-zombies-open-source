cmake_minimum_required(VERSION 3.20)
project(UltimoRefugioLimits LANGUAGES C CXX)
set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

add_library(minhook STATIC
    third_party/minhook/src/buffer.c third_party/minhook/src/hook.c
    third_party/minhook/src/trampoline.c third_party/minhook/src/hde/hde64.c)
target_include_directories(minhook PUBLIC third_party/minhook/include)

# Todo menos el arranque, para probarlo sin el juego.
add_library(core STATIC
    src/logging/log.cpp
    src/safety/memory.cpp src/safety/game_version.cpp
    src/scanning/pattern.cpp src/scanning/image.cpp
    src/hooking/patch.cpp src/hooking/near_stub.cpp src/hooking/call_redirect.cpp src/hooking/hook_set.cpp
    src/pools/pool_view.cpp src/pools/global_pools.cpp
    src/pools/census/allocate_watch.cpp src/pools/census/allocate_hook.cpp
    src/pools/resize/size_table.cpp src/pools/resize/size_sites.cpp src/pools/resize/size_hook.cpp
    src/settings/ini_reader.cpp src/settings/profile.cpp
    src/streaming/heap_plan.cpp src/streaming/stream_plan.cpp src/streaming/texture_budget.cpp
    src/channel/shared_writer.cpp
    src/telemetry/row_builder.cpp src/telemetry/process_usage.cpp src/telemetry/sampler.cpp)
target_include_directories(core PUBLIC src)
target_compile_options(core PRIVATE -Wall -Wextra)
target_link_libraries(core PUBLIC minhook version dxgi psapi)

add_library(limits SHARED src/dllmain.cpp src/startup/composition.cpp src/startup/early_trigger.cpp
    src/startup/installer.cpp src/startup/paths.cpp)
set_target_properties(limits PROPERTIES PREFIX "" SUFFIX ".asi" OUTPUT_NAME "UltimoRefugioLimits")
target_compile_options(limits PRIVATE -Wall -Wextra)
target_link_libraries(limits PRIVATE core)
target_link_options(limits PRIVATE -static -s)

enable_testing()
add_executable(limits_tests tests/main.cpp tests/unit_tests.cpp tests/dump_tests.cpp)
target_link_libraries(limits_tests PRIVATE core)
target_link_options(limits_tests PRIVATE -static)
set(GTA_TEXT_DUMP "C:/Program Files (x86)/Steam/steamapps/common/Grand Theft Auto V/scripts/UltimoRefugio/gta5-text.bin"
    CACHE FILEPATH "Volcado del .text descifrado (tools/crash_hook.js); si no existe se omiten esas pruebas")
add_test(NAME limits COMMAND limits_tests "${GTA_TEXT_DUMP}" "${CMAKE_CURRENT_SOURCE_DIR}/config/UltimoRefugioLimits.ini")
