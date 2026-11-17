
namespace Backend.Services
{
    public class AdubacaoTrigoFundacao
    {
        // Nitrogênio na semeadura (kg/ha)
        public double Ntrigo()
        {
            return 20;
        }

        // Fósforo (P2O5) na semeadura (kg/ha)
        public double Ftrigo(string exigencia, double tonelada)
        {
            if (tonelada == 3)
                return exigencia == "Alto" ? 30 : 60;

            if (tonelada == 4)
                return exigencia == "Alto" ? 35 : 70;

            return exigencia == "Alto" ? 40 : 80;
        }

        // Potássio (K2O) na semeadura (kg/ha)
        public double Ktrigo(string exigencia, double tonelada)
        {
            if (tonelada == 3)
                return exigencia == "Alto" ? 15 : 30;

            if (tonelada == 4)
                return exigencia == "Alto" ? 20 : 40;

            return exigencia == "Alto" ? 25 : 50;
        }
    }

    public class AdubacaoTrigoCobertura
    {
        // Dose de nitrogênio em cobertura (kg/ha)
        public double NCcoberturaTrigo(double tonelada)
        {
            if (tonelada == 3)
                return 10;

            if (tonelada == 4)
                return 40;

            return 70;
        }

        // Aplicação no início do perfilhamento,
        // cerca de 14 dias após a emergência.
        public double NPerfilhamentoTrigo(double tonelada)
        {
            return NCcoberturaTrigo(tonelada);
        }
    }
}
