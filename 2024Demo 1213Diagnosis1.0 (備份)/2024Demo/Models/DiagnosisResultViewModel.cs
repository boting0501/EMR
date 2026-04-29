using System.Collections.Generic;
using static _2024Demo.Controllers.PatientController;

namespace _2024Demo.Models
{
    public class DiagnosisResultViewModel
    {
        public string OriginalSymptom { get; set; }
        public List<string> Synonyms { get; set; }
        public List<SymptomDiagnosisModel> Diagnoses { get; set; }
    }
}
