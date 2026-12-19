using System.Collections.Generic;

namespace billiards_wpf_.Research
{
    internal class EnergyExperiment
    {
        public string Name { get; set; } = string.Empty;

        public List<ResearchSample> Samples { get; set; } = new List<ResearchSample>();

        public ExperimentParameters Parameters { get; set; } = new ExperimentParameters();
    }
}