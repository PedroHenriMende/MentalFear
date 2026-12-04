using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

internal static class Quarto13Audio
{
    private const int Rate = 22050;
    private const double Tau = Math.PI * 2;

    public static void CreateClips(string directory, Dictionary<string, AudioClip> clips)
    {
        // Os efeitos são sintetizados localmente, sem arquivos de bibliotecas externas.
        var sources = new Dictionary<string, (float seconds, Func<double, double, double> sample)>
        {
            ["recepcao"] = (12f, (t, n) => .12 * (Tone(t, 110) + .4 * Tone(t, 165)) *
                (.50 + .45 * Tone(t, .25)) + .02 * Tone(t, 220)),
            ["ambiente"] = (12f, (t, n) => .22 * Tone(t, 55) * (.64 + .35 * Tone(t, .25)) +
                .065 * Tone(t, 92) + .026 * n),
            ["tosse_seca"] = (.74f, (t, n) => CoughBurst(t - .035, n, 122, .78)),
            ["danca_consultorio"] = (4.06f, (t, n) => DanceBeat(t, n)),
            ["maos_na_parede"] = (2.2f, (t, n) => .29 * n * Math.Pow(Math.Max(0d, Tone(t, 4.2)), 1.6) *
                Math.Exp(-1.75 * t) + Hits(t, n, .19, 54, 5, .44)),
            ["tosse_dupla"] = (.84f, (t, n) => CoughBurst(t - .035, n, 153, .80) +
                CoughBurst(t - .34, n, 140, .53)),
            ["campainha"] = (1.55f, (t, n) => Math.Exp(-4 * t) *
                (.43 * Tone(t, 890) + .20 * Tone(t, 1321) + .10 * Tone(t, 1583))),
            ["zumbido"] = (3.65f, (t, n) => .18 * Tone(t, 790) * (.72 + .25 * Tone(t, 5f)) *
                Math.Min(1, t * 5) * Math.Min(1, (3.65 - t) * .7)),
            ["porta"] = (1.1f, (t, n) => .19 * Math.Sin(Tau * (90*t + 30*t*t)) *
                Math.Abs(Tone(t, 9)) * (1.1 - t) + .065 * n * (1.1 - t)),
            ["buu"] = (.85f, (t, n) => .46 * Math.Sin(Tau * (126*t - 28*t*t)) * Math.Sin(Math.PI*t/.85)
                * (.77 + .23 * Tone(t, 27))),
            ["risada"] = (1.4f, (t, n) => .33 * Math.Sin(Tau*(360*t + 10*t*t + .32*Tone(t, 4))) *
                Math.Pow(Math.Max(0, Tone(t, 4.5)), 2) * (1 - .54 * t)),
            ["ossos"] = (.95f, (t, n) => Hits(t, n, .09, 85, 6, .76)),
            ["corneta"] = (1.35f, (t, n) => .29 * Math.Tanh(2.5 * Tone(t, 295)) *
                Math.Pow(Math.Max(0, Tone(t, 2.3)), .5)),
            ["tensao"] = (5.0f, (t, n) => .16 * (Tone(t, 62) + Tone(t, 68)) *
                Math.Sin(Math.PI*t/5) + .025*n),
            ["estatica"] = (1.5f, (t, n) => .31 * n * Math.Exp(-.75*t)),
            ["grito"] = (1.04f, (t, n) => .38 * Math.Tanh(1.2 * Math.Sin(Tau *
                (560*t - 72*t*t + .18*Tone(t, 22)))) * Math.Sin(Math.PI*t/1.04)),
            ["gaveta"] = (2.0f, (t, n) => .21*n * Math.Exp(-2.5*t) +
                .28 * Tone(t, 105) * Math.Exp(-3*t) + Hits(t, n, .36, 44, 3, .41)),
            ["monitor"] = (1.23f, (t, n) => t > .19 ? 0 :
                .48 * Tone(t, 910) * Math.Min(1, t*190) * Math.Min(1, (.19-t)*32)),
            ["batidas"] = (.63f, (t, n) => Hits(t, n, .25, 82, 2, .76)),
        };

        foreach (var entry in sources)
        {
            string spoken = $"{Quarto13Scene.Root}/Audio/{entry.Key}.wav";
            string generated = $"{directory}/{entry.Key}.wav";
            if (!File.Exists(spoken) && !File.Exists(generated))
                WriteWave(generated, entry.Value.seconds, entry.Value.sample, entry.Key);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (var entry in sources)
        {
            string file = $"{Quarto13Scene.Root}/Audio/{entry.Key}.wav";
            if (!File.Exists(file)) file = $"{directory}/{entry.Key}.wav";
            clips.Add(entry.Key, AssetDatabase.LoadAssetAtPath<AudioClip>(file));
        }

        foreach (string name in new[]
        {
            "ocupado", "recado", "avo", "protagonista_chegada", "protagonista_corredor", "protagonista_final_revelacao"
        })
            clips.Add(name, AssetDatabase.LoadAssetAtPath<AudioClip>(
                $"{Quarto13Scene.Root}/Audio/Dublagem/{name}.wav"));

        clips.Add("grito_inicio",
            AssetDatabase.LoadAssetAtPath<AudioClip>($"{Quarto13Scene.Root}/Audio/grito_inicio.wav"));
    }

    private static double Tone(double time, double frequency) => Math.Sin(Tau * frequency * time);

    private static double DanceBeat(double time, double noise)
    {
        const double beat = .25;
        int step = Math.Min(15, (int)(time / beat));
        double age = time - step * beat;
        double pitch = DanceNotes[step % DanceNotes.Length];
        double pluck = Math.Min(1d, age * 160) * Math.Exp(-age * 19);
        double melody = .40 * pluck * (Tone(age, pitch) + .17 * Tone(age, pitch * 2));
        double tap = step % 2 == 0 ? .42 * Math.Exp(-age * 27) * Tone(age, 84) :
            .20 * Math.Exp(-age * 40) * noise;
        return melody + tap;
    }

    private static readonly double[] DanceNotes = { 220, 261.63, 329.63, 392, 293.66, 349.23, 329.63, 261.63 };

    private static double CoughBurst(double t, double noise, double pitch, double gain)
    {
        if (t < 0 || t > .40) return 0;
        double attack = Math.Min(1, t / .020);
        double throat = .55 * Tone(t, pitch) + .26 * Tone(t, pitch * 2.08) + .11 * Tone(t, pitch * 3.01);
        double pressure = (.69 + .26 * Tone(t, 42) + .05 * Tone(t, 77));
        double air = noise * (.39 + .22 * Tone(t, 630) + .13 * Tone(t, 1150));
        return gain * attack * (throat * pressure * Math.Exp(-15 * t) + air * Math.Exp(-9.5 * t));
    }

    private static double Hits(double t, double noise, double spacing, double frequency, int count, double volume)
    {
        double result = 0;
        for (int i = 0; i < count; i++)
        {
            double age = t - i * spacing;
            if (age >= 0) result += volume * Math.Exp(-age * 33) *
                (.65 * Tone(age, frequency + i*17) + .35 * noise);
        }
        return result;
    }

    private static void WriteWave(string file, float duration, Func<double, double, double> sample, string name)
    {
        int length = (int)(duration * Rate);
        var noise = new System.Random(13);
        using var writer = new BinaryWriter(File.Create(file));
        writer.Write(new[] { 'R', 'I', 'F', 'F' });
        writer.Write(36 + length * 2);
        writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(Rate);
        writer.Write(Rate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write(new[] { 'd', 'a', 't', 'a' });
        writer.Write(length * 2);
        double edge = name is "recepcao" or "ambiente" ? .10 : .025;
        for (int i = 0; i < length; i++)
        {
            double t = i / (double)Rate;
            double fade = Math.Min(1, Math.Min(t, duration - t) / edge);
            double value = sample(t, noise.NextDouble() * 2 - 1) * fade;
            writer.Write((short)(Math.Max(-1, Math.Min(1, value)) * short.MaxValue));
        }
    }
}
