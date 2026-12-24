using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using NAudio.Wave;

namespace Rodaje
{
    /// <summary>Graba la pantalla principal con ffmpeg y el sonido del sistema en un WAV aparte.</summary>
    internal sealed class Recorder
    {
        private readonly string _ffmpeg, _folder;
        private Process _video;
        private WasapiLoopbackCapture _audio;
        private WaveFileWriter _wave;

        public Recorder(string ffmpeg, string folder)
        {
            _ffmpeg = ffmpeg;
            _folder = folder;
            Directory.CreateDirectory(folder);
        }

        public void Start(string id, float seconds)
        {
            string video = Path.Combine(_folder, id + ".mp4");
            _video = Process.Start(new ProcessStartInfo(_ffmpeg,
                "-y -v error -f lavfi -i ddagrab=framerate=60:draw_mouse=0 -vf hwdownload,format=bgra,format=nv12 " +
                "-t " + seconds.ToString("0.0", CultureInfo.InvariantCulture) + " -c:v h264_mf -hw_encoding 1 -b:v 50M \"" + video + "\"")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true });
            _audio = new WasapiLoopbackCapture();
            var wave = _wave = new WaveFileWriter(Path.Combine(_folder, id + ".wav"), _audio.WaveFormat);
            _audio.DataAvailable += (s, e) =>
            {
                lock (wave) { if (wave.CanWrite && wave.Length < seconds * wave.WaveFormat.AverageBytesPerSecond) wave.Write(e.Buffer, 0, e.BytesRecorded); }
            };
            _audio.StartRecording();
        }

        /// <summary>Cierra los dos archivos. Falso si ffmpeg no llegó a grabar.</summary>
        public bool Stop()
        {
            if (_video == null) return false;
            _audio.StopRecording();
            lock (_wave) _wave.Dispose();
            _audio.Dispose();
            // Puede haber terminado solo por el tope: entonces vale si salió bien.
            bool ok = !_video.HasExited || _video.ExitCode == 0;
            if (!_video.HasExited)
            {
                _video.StandardInput.Write("q");
                _video.StandardInput.Flush();
                if (!_video.WaitForExit(8000)) _video.Kill();
            }
            _video = null;
            return ok;
        }
    }
}
