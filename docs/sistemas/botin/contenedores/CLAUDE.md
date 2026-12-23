# Muebles y búsqueda

## Búsqueda (`src/search/`)
- `SearchSession`: tiempo, animación, barra (sin sonido ni ruido). La cancelan actuar, atrás, moverse, herida, caída, subirse o que desaparezca lo registrado.
- El botín se genera y se marca solo al terminar: cancelar no consume. Lo ya registrado se abre sin esperar.
- Registrar es instantáneo (`SearchSettings`, base 0): sin barra ni animación; `tiempo_*` de `botin.ini` no tiene efecto.

## Muebles de interior (`src/containers/`)
- Salen de las filas `P|` de `data/interiores/mlo.txt` (nombre del modelo): `ContainerClassifier` decide el tipo, `ContainerPicker` elige hasta 20 por interior.
- `ContainerProfile`: huecos, kilos, probabilidad de vacío y peso de cada grupo.
- La habitación afina el lugar (`items/RoomPlaces.cs`: cocina, baño, dormitorio, taquillas, armería…).
- Contenido determinista (semilla, clave del interior, ciclo); se guarda como `cont:` desde que se abre, para que un autoguardado con el menú abierto no duplique.
- Con muebles, en el suelo del interior sale la mitad de objetos (`interiors/loot/InteriorLoot.cs`).
- Caja fuerte: con `safe_key` se abre en el tiempo de un mueble.
- Armarios y taquillas: a veces un conjunto completo (`ClothingSets`).
- Menú: `vehicles/storage/StorageMenu` con cualquier `IStorageSource`.

## Cajas exteriores
- `resources/Scavenging.cs`: cajas de zona, reposición a los 25 min. Los sitios entrables ya no tienen cajas dentro.
