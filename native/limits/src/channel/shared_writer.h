#pragma once
#include "channel/shared_layout.h"
#include <string>
#include <vector>

namespace ur {
// Publica el estado en un archivo mapeado; la secuencia impar marca escritura en curso.
class SharedWriter {
public:
    bool open(const std::wstring& path, const wchar_t* mappingName);
    void publish(channel::Header header, const std::vector<channel::Row>& rows);
private:
    std::uint8_t* view_ = nullptr;
    std::uint32_t sequence_ = 0;
};
}
