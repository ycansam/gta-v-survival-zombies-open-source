# Ropa, armas y linterna

## Ropa (`src/bag/clothing/`)
- `GarmentWear`: estado y sangre por identidad de prenda (dos iguales comparten). La ropa no se gasta: conserva el estado con el que se encontró; la protección va del 40 al 100 % según ese estado.
- Guardado: `ropa_estado=`, `ropa_sangre=`. Ropero limitado (`ClothingSettings.ClosetLimit`).
- Sangre: gasta energía hasta lavarla con antiséptico o bajo la lluvia.

## Intemperie (`resources/Exposure.cs`, `Wetness.cs`)
- Cada 30 s: lluvia o nieve sin partes del cuerpo cubiertas suficientes gasta comida; la nieve hace daño.
- Empapado (2 o más) la ropa abriga una parte menos y el personaje se ve mojado.

## Armas (`src/weapons/wear/`)
- `WeaponWear`: estado por hash, viaja con `WeaponData` (cuarto campo opcional).
- `JamRule`: ≥75 nunca se encasquilla; ≥45 0,4 % por disparo; menos, 2 %. Se despeja con recargar.
- `gun_kit` suma 45, `gun_parts` deja el arma a 100. Disparar no gasta el arma.
- `gun_case`: accesorio, munición y a veces pistola, al suelo.
- Cargadores `mag_pistol` 12, `mag_smg` 30, `mag_rifle` 30 balas (`bag/AmmoLoad.cs`).

## Linterna (`bag/Torch.cs`)
- No gasta pilas.
