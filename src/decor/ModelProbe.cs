using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Decor
{
    /// <summary>Comprueba de a un candidato por fotograma qué modelos existen y miden lo esperado, y lo apunta.</summary>
    internal sealed class ModelProbe
    {
        private const int MaxWaitFrames = 100;

        private readonly string _path;
        private readonly Action _done;
        private readonly Queue<KeyValuePair<DecorKind, string>> _queue = new Queue<KeyValuePair<DecorKind, string>>();
        private readonly StringBuilder _lines = new StringBuilder();
        private KeyValuePair<DecorKind, string> _current;
        private Model _model;
        private int _waited, _total, _valid;

        public ModelProbe(string path, Action done)
        {
            _path = path;
            _done = done;
        }

        public bool Running { get; private set; }

        public void Start(IEnumerable<KeyValuePair<DecorKind, string>> candidates)
        {
            _queue.Clear();
            _lines.Clear();
            _total = _valid = 0;
            foreach (var c in candidates) if (!DecorBan.Is(c.Value)) _queue.Enqueue(c);
            _total = _queue.Count;
            _model = default(Model);
            _current = default(KeyValuePair<DecorKind, string>);
            Running = true;
            _lines.AppendLine("# tipo;nombre;ancho;fondo;alto");
            _lines.AppendLine("# catalogo;" + DecorCatalog.Version);
        }

        public void Update()
        {
            if (!Running) return;
            if (_current.Value == null)
            {
                if (_queue.Count == 0) { Finish(); return; }
                _current = _queue.Dequeue();
                _model = new Model(_current.Value);
                _waited = 0;
                if (!_model.IsInCdImage || !_model.IsValid)
                {
                    Discard("no existe");
                    return;
                }
                _model.Request();
                return;
            }
            if (!_model.IsLoaded)
            {
                if (++_waited > MaxWaitFrames) Discard("no carga");
                return;
            }
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, _model.Hash, min, max);
            Vector3 low = min.GetResult<Vector3>(), high = max.GetResult<Vector3>();
            float width = high.X - low.X, depth = high.Y - low.Y, height = high.Z - low.Z;
            string reason = Reject(_current.Key, height);
            if (reason != null) Discard(reason + $" alto={height.ToString("0.0", CultureInfo.InvariantCulture)}");
            else
            {
                _valid++;
                _lines.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0};{1};{2:0.00};{3:0.00};{4:0.00}", _current.Key, _current.Value, width, depth, height));
                _model.MarkAsNoLongerNeeded();
                _current = default(KeyValuePair<DecorKind, string>);
            }
        }

        private static string Reject(DecorKind kind, float height)
        {
            switch (kind)
            {
                case DecorKind.Grass:
                case DecorKind.Weed: return height > 1.6f ? "demasiado alto" : null;
                case DecorKind.Bush: return height > 3.5f ? "demasiado alto" : null;
                case DecorKind.Tree: return height < 3f ? "demasiado bajo" : null;
                case DecorKind.Litter:
                case DecorKind.Bag: return height > 1.2f ? "demasiado alto" : null;
                default: return null;
            }
        }

        private void Discard(string reason)
        {
            _lines.AppendLine($"#descartado;{_current.Key};{_current.Value};{reason}");
            if (_model.IsValid) _model.MarkAsNoLongerNeeded();
            _current = default(KeyValuePair<DecorKind, string>);
        }

        private void Finish()
        {
            Running = false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.WriteAllText(_path, _lines.ToString());
            }
            catch (IOException) { }
            StuckLog.Trace($"decor: modelos validos {_valid}/{_total}");
            _done();
        }
    }
}
