#include "logging/log.h"
#include <windows.h>

namespace ur {
void ILog::line(const char* format, ...) {
    char text[512];
    va_list args;
    va_start(args, format);
    std::vsnprintf(text, sizeof text, format, args);
    va_end(args);
    write(text);
}

FileLog::FileLog(const std::wstring& path) {
    MoveFileExW(path.c_str(), (path + L".anterior.log").c_str(), MOVEFILE_REPLACE_EXISTING);
    file_ = _wfopen(path.c_str(), L"w");
}

FileLog::~FileLog() {
    if (file_) std::fclose(file_);
}

void FileLog::write(const std::string& line) {
    if (!file_) return;
    std::lock_guard<std::mutex> lock(gate_);
    SYSTEMTIME t;
    GetLocalTime(&t);
    std::fprintf(file_, "%02u:%02u:%02u.%03u %s\n", t.wHour, t.wMinute, t.wSecond, t.wMilliseconds, line.c_str());
    std::fflush(file_);
}
}
