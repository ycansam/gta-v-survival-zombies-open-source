#pragma once

namespace ur {
// Crea y conecta las piezas. attach() va en DllMain; lo demás ocurre al primer disparo del juego.
void attach(void* pluginModule);
}
