#include "check.h"

int main(int argc, char** argv) {
    test::unitTests(argc > 2 ? argv[2] : "");
    test::dumpTests(argc > 1 ? argv[1] : "");
    std::printf("%d comprobaciones, %d fallos\n", test::checks, test::failures);
    return test::failures ? 1 : 0;
}
