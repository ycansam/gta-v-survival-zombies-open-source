#pragma once
#include <cstdio>
#include <string>

namespace test {
inline int checks = 0, failures = 0;
inline void check(bool ok, const char* what) {
    ++checks;
    if (!ok) { ++failures; std::printf("FALLO: %s\n", what); }
}
void unitTests(const std::string& iniPath);
void dumpTests(const std::string& dumpPath);
}
#define CHECK(x) test::check((x), #x)
