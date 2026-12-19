using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace billiards_wpf_.Research
{
    internal static class CsvExporter
    {
        public static void Export(string filePath, IReadOnlyList<EnergyExperiment> experiments)
        {
            var csv = new StringBuilder();

            var culture = CultureInfo.GetCultureInfo("ru-RU");

            csv.AppendLine(
                "Эксперимент;Время;Энергия;" +
                "Импульс X;Импульс Y;Модуль импульса;" +
                "Столкновения шар-шар;Столкновения шар-борт;" +
                "Скорость;Угол;Трение;" +
                "Упругость шаров;Упругость бортов");

            for (int i = 0; i < experiments.Count; i++)
            {
                var experiment = experiments[i];
                var p = experiment.Parameters;

                foreach (var sample in experiment.Samples)
                {
                    csv.AppendLine(string.Join(";",
                        (i + 1).ToString(),
                        sample.Time.ToString("F6", culture),
                        sample.Energy.ToString("G17", culture),

                        sample.MomentumX.ToString("G17", culture),
                        sample.MomentumY.ToString("G17", culture),
                        sample.MomentumMagnitude.ToString("G17", culture),

                        sample.BallCollisions.ToString(),
                        sample.WallCollisions.ToString(),

                        p.Speed.ToString(culture),
                        p.Angle.ToString(culture),
                        p.Friction.ToString(culture),
                        p.BallRestitution.ToString(culture),
                        p.WallRestitution.ToString(culture)
                    ));
                }
            }

            File.WriteAllText(filePath, csv.ToString(), new UTF8Encoding(true));
        }
    }
}