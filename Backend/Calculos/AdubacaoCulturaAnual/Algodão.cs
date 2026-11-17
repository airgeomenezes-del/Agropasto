

namespace Backend.Services
{
    public class AdubacaoAlgodaoFundacao
    {
        // Nitrogênio na semeadura (kg/ha)
        public double NAlgodao(string exigencia, double tonelada)
        {
            if (tonelada == 3)
                return 15;
            else if (tonelada == 4)
                return 25;
            else if (tonelada == 5)
                return 25;
            else
                return 25;
        }

        // Fósforo (P2O5) na semeadura (kg/ha)
        public double FAlgodao(string exigencia, double tonelada)
        {
            if (tonelada == 3)
                return exigencia == "Alto" ? 30 : 60;
            else if (tonelada == 4)
                return exigencia == "Alto" ? 40 : 80;
            else if (tonelada == 5)
                return exigencia == "Alto" ? 50 : 100;
            else
                return exigencia == "Alto" ? 60 : 120;
        }

        // Potássio (K2O) na semeadura (kg/ha)
        public double KAlgodao(string exigencia, double tonelada)
        {
            if (tonelada == 3)
                return exigencia == "Alto" ? 20 : 40;
            else if (tonelada == 4)
                return exigencia == "Alto" ? 30 : 60;
            else if (tonelada == 5)
                return exigencia == "Alto" ? 40 : 80;
            else
                return exigencia == "Alto" ? 50 : 100;
        }

        // Verifica se o K2O deve ser parcelado.
        public bool DeveParcelarPotassio(
            string exigencia,
            double tonelada)
        {
            return KAlgodao(exigencia, tonelada) > 60;
        }

        // Dose de K2O aplicada na semeadura.
        // Se a dose total for superior a 60 kg/ha,
        // aplicar metade no sulco.
        public double KAlgodaoSemeadura(
            string exigencia,
            double tonelada)
        {
            double doseTotal = KAlgodao(exigencia, tonelada);

            if (doseTotal > 60)
                return doseTotal * 0.50;

            return doseTotal;
        }

        // Dose de K2O em cobertura,
        // 30 dias após a germinação.
        public double KAlgodaoCobertura(
            string exigencia,
            double tonelada)
        {
            double doseTotal = KAlgodao(exigencia, tonelada);

            if (doseTotal > 60)
                return doseTotal * 0.50;

            return 0;
        }

        // Alternativa: dose total de K2O
        // a lanço em pré-semeadura.
        public double KAlgodaoPreSemeadura(
            string exigencia,
            double tonelada)
        {
            return KAlgodao(exigencia, tonelada);
        }

        internal double KAlgodaoCobertura(double kFundacaoAnual)
        {
            throw new NotImplementedException();
        }

        internal double KAlgodaoSemeadura(double kFundacaoAnual)
        {
            throw new NotImplementedException();
        }
    }

    public class AdubacaoAlgodaoCobertura
    {
        // Nitrogênio em cobertura (kg/ha)
        public double NCcoberturaAlgodao(double tonelada)
        {
            if (tonelada == 3)
                return 40;
            else if (tonelada == 4)
                return 70;
            else if (tonelada == 5)
                return 100;
            else
                return 130;
        }

        // Primeira aplicação de N:
        // 30 dias após a emergência.
        // Para doses superiores a 40 kg/ha,
        // aplicar metade nessa etapa.
        public double NAlgodaoPrimeiraCobertura(double tonelada)
        {
            double dose = NCcoberturaAlgodao(tonelada);

            if (dose > 40)
                return dose * 0.50;

            return dose;
        }

        // Segunda aplicação de N:
        // 50 dias após a emergência.
        // Somente para doses superiores a 40 kg/ha.
        public double NAlgodaoSegundaCobertura(double tonelada)
        {
            double dose = NCcoberturaAlgodao(tonelada);

            if (dose > 40)
                return dose * 0.50;

            return 0;
        }
    }
}
