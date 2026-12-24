#pragma once
#include <cstdarg>
#include <cstdio>
#include <mutex>
#include <string>

namespace ur {
struct ILog {
    virtual ~ILog() = default;
    virtual void write(const std::string& line) = 0;
    void line(const char* format, ...);
};

// Archivo de registro; el de la sesión anterior queda como .anterior.log.
class FileLog : public ILog {
public:
    explicit FileLog(const std::wstring& path);
    ~FileLog() override;
    void write(const std::string& line) override;
private:
    std::FILE* file_ = nullptr;
    std::mutex gate_;
};
}
