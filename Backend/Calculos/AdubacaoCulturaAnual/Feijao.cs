
namespace Backend.Services
{
    public class AdubacaoFeijaoFundacao
    {
        // Nitrogênio na semeadura
        public double Nfeijao()
        {
            return 20;
        }

        // Fósforo (P2O5) na semeadura
        public double Ffeijao(string exigencia, double tonelada)
        {
            if (tonelada == 3)
            {
                if (exigencia == "Alto")
                    return 30;
                else
                    return 60;
            }
            else if (tonelada == 4)
            {
                if (exigencia == "Alto")
                    return 40;
                else
                    return 80;
            }
            else
            {
                if (exigencia == "Alto")
                    return 60;
                else
                    return 120;
            }
        }

        // Potássio (K2O) na semeadura
        public double Kfeijao(string exigencia, double tonelada)
        {
            if (tonelada == 3)
            {
                if (exigencia == "Alto")
                    return 40;
                else
                    return 60;
            }
            else if (tonelada == 4)
            {
                if (exigencia == "Alto")
                    return 50;
                else
                    return 80;
            }
            else
            {
                if (exigencia == "Alto")
                    return 70;
                else
                    return 100;
            }
        }
    }

    public class AdubacaoFeijaoCobertura
    {
        // Nitrogênio em cobertura (kg/ha)
        public double NCcoberturaFeijao(double tonelada)
        {
            if (tonelada == 3)
                return 40;
            else if (tonelada == 4)
                return 60;
            else
                return 80;
        }
    }
}
