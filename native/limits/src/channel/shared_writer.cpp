#include "channel/shared_writer.h"
#include <windows.h>
#include <algorithm>
#include <atomic>
#include <cstring>

namespace ur {
bool SharedWriter::open(const std::wstring& path, const wchar_t* mappingName) {
    HANDLE file = CreateFileW(path.c_str(), GENERIC_READ | GENERIC_WRITE, FILE_SHARE_READ | FILE_SHARE_WRITE, nullptr,
                              OPEN_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr);
    if (file == INVALID_HANDLE_VALUE) return false;
    HANDLE mapping = CreateFileMappingW(file, nullptr, PAGE_READWRITE, 0, channel::Size, mappingName);
    CloseHandle(file);
    if (!mapping) return false;
    view_ = static_cast<std::uint8_t*>(MapViewOfFile(mapping, FILE_MAP_WRITE, 0, 0, channel::Size));
    if (view_) std::memset(view_, 0, channel::Size);
    return view_ != nullptr;   // el mapeo vive lo que el proceso
}

void SharedWriter::publish(channel::Header header, const std::vector<channel::Row>& rows) {
    if (!view_) return;
    auto sequence = reinterpret_cast<volatile std::uint32_t*>(view_ + offsetof(channel::Header, sequence));
    *sequence = ++sequence_;
    std::atomic_thread_fence(std::memory_order_seq_cst);
    header.magic = channel::Magic;
    header.version = channel::Version;
    header.size = channel::Size;
    header.sequence = sequence_;
    header.poolCount = static_cast<std::uint32_t>(std::min(rows.size(), channel::MaxRows));
    std::memcpy(view_, &header, sizeof header);
    if (header.poolCount) std::memcpy(view_ + channel::RowsOffset, rows.data(), header.poolCount * sizeof(channel::Row));
    std::atomic_thread_fence(std::memory_order_seq_cst);
    *sequence = ++sequence_;
}
}
