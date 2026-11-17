

namespace Backend.Services
{
    public class AdubacaoSojaFundacao
    {
        // Fósforo (P2O5) na semeadura (kg/ha)
        public double Fsoja(string exigencia, double tonelada)
        {
            if (tonelada == 3)
            {
                return exigencia == "Alto" ? 30 : 60;
            }
            else if (tonelada == 4)
            {
                return exigencia == "Alto" ? 40 : 80;
            }
            else
            {
                return exigencia == "Alto" ? 50 : 100;
            }
        }

        // Dose total de potássio (K2O) (kg/ha)
        public double Ksoja(string exigencia, double tonelada)
        {
            if (tonelada == 3)
            {
                return exigencia == "Alto" ? 40 : 60;
            }
            else if (tonelada == 4)
            {
                return exigencia == "Alto" ? 50 : 80;
            }
            else
            {
                return exigencia == "Alto" ? 70 : 100;
            }
        }

        // Verifica se o potássio deve ser parcelado.
        // A regra se aplica somente a doses superiores a 60 kg/ha.
        public bool DeveParcelarPotassioSoja(
            string exigencia,
            double tonelada)
        {
            return Ksoja(exigencia, tonelada) > 60;
        }

        // K2O aplicado na semeadura (kg/ha).
        // Se a dose total superar 60, aplica 50%.
        public double KSojaSemeadura(
            string exigencia,
            double tonelada)
        {
            double doseTotal = Ksoja(exigencia, tonelada);

            if (doseTotal > 60)
                return doseTotal * 0.50;

            return doseTotal;
        }

        // K2O aplicado em cobertura, 30 dias após a germinação (kg/ha).
        // Se a dose total superar 60, aplica os 50% restantes.
        public double KSojaCobertura(
            string exigencia,
            double tonelada)
        {
            double doseTotal = Ksoja(exigencia, tonelada);

            if (doseTotal > 60)
                return doseTotal * 0.50;

            return 0;
        }

        // Dose total de K2O aplicada a lanço em pré-semeadura (kg/ha).
        public double KSojaPreSemeadura(
            string exigencia,
            double tonelada)
        {
            return Ksoja(exigencia, tonelada);
        }

        internal double KSojaSemeadura(double kFundacaoAnual)
        {
            throw new NotImplementedException();
        }

        internal double KSojaCobertura(double kFundacaoAnual)
        {
            throw new NotImplementedException();
        }
    }
}
