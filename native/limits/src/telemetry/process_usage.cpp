#include "telemetry/process_usage.h"
#include <windows.h>
#include <dxgi1_4.h>
#include <psapi.h>

namespace ur {
std::uint64_t privateBytes() {
    PROCESS_MEMORY_COUNTERS_EX counters{};
    counters.cb = sizeof counters;
    return GetProcessMemoryInfo(GetCurrentProcess(), reinterpret_cast<PROCESS_MEMORY_COUNTERS*>(&counters), sizeof counters)
               ? counters.PrivateUsage : 0;
}

VideoMemory::~VideoMemory() {
    if (adapter_) adapter_->Release();
}

bool VideoMemory::query(std::uint64_t& used, std::uint64_t& budget) {
    if (!tried_) {
        tried_ = true;
        IDXGIFactory1* factory = nullptr;
        if (SUCCEEDED(CreateDXGIFactory1(__uuidof(IDXGIFactory1), reinterpret_cast<void**>(&factory)))) {
            IDXGIAdapter1* adapter = nullptr;
            SIZE_T best = 0;
            for (UINT i = 0; factory->EnumAdapters1(i, &adapter) == S_OK; ++i) {
                DXGI_ADAPTER_DESC1 description{};
                adapter->GetDesc1(&description);
                IDXGIAdapter3* modern = nullptr;
                if (description.DedicatedVideoMemory > best &&
                    SUCCEEDED(adapter->QueryInterface(__uuidof(IDXGIAdapter3), reinterpret_cast<void**>(&modern)))) {
                    if (adapter_) adapter_->Release();
                    adapter_ = modern;
                    best = description.DedicatedVideoMemory;
                }
                adapter->Release();
            }
            factory->Release();
        }
    }
    DXGI_QUERY_VIDEO_MEMORY_INFO info{};
    if (!adapter_ || FAILED(adapter_->QueryVideoMemoryInfo(0, DXGI_MEMORY_SEGMENT_GROUP_LOCAL, &info))) return false;
    used = info.CurrentUsage;
    budget = info.Budget;
    return true;
}
}
