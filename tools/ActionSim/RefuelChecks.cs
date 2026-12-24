using System;
using UltimoRefugio.Vehicles;

namespace ActionSim
{
    internal static class RefuelChecks
    {
        public static void Run(Action<bool, string> check)
        {
            RefuelOffer Of(float? level, float? stock, int cans, bool room = true) =>
                RefuelChoice.Of(level, stock, cans, room, 10f, 40f);
            check(Of(90f, 200f, 0) == RefuelOffer.Pump, "gasolina: al 90 % se sigue repostando en el surtidor");
            check(Of(95f, 200f, 2) == RefuelOffer.Pump, "gasolina: con bidones, en el surtidor manda el coche");
            check(Of(100f, 200f, 0) == RefuelOffer.FillCan, "gasolina: coche lleno, se llena el bidón");
            check(Of(null, 200f, 1) == RefuelOffer.FillCan, "gasolina: sin coche, se llena el bidón");
            check(Of(100f, 200f, 0, false) == RefuelOffer.None, "gasolina: lleno y sin sitio para bidón");
            check(Of(50f, null, 3) == RefuelOffer.None, "gasolina: fuera de la gasolinera el bidón no estorba");
            check(Of(5f, null, 1) == RefuelOffer.UseCan, "gasolina: casi vacío, bidón");
            check(Of(5f, 0f, 1) == RefuelOffer.UseCan, "gasolina: surtidor vacío y casi sin gasolina, bidón");
            check(Of(50f, 0f, 1) == RefuelOffer.EmptyStation, "gasolina: surtidor vacío");
            check(Of(null, 20f, 0) == RefuelOffer.None, "gasolina: quedan pocos litros para un bidón");
        }
    }
}
