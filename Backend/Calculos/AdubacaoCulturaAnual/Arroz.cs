namespace Backend.Services
{
    public class AdubacaoArrozFundacao
    {
        // Nitrogênio na semeadura
        public double NArroz(string exigencia, double tonelada)
        {
            if (tonelada == 3)
            { 
               return 10;
            }
            else if (tonelada== 4)
            {
               return 20;
            }
            else 
            {
               return 20;
            }
        }

        // Fósforo (P2O5) na semeadura
        public double FArroz(string exigencia, double tonelada)
        {
            if (tonelada == 3)
            {
                if (exigencia == "Alto")
                    return 20;
                else
                    return 40;
            }
            else if (tonelada == 4)
            {
                if (exigencia == "Alto")
                    return 30;
                else
                    return 60;
            }
            else
            {
                if (exigencia == "Alto")
                    return 35;
                else
                    return 75;
            }
        }

        // Potássio (K2O) na semeadura
        public double KArroz(string exigencia, double tonelada)
        {
            if (tonelada == 3)
            {
                if (exigencia == "Alto")
                    return 20;
                else
                    return 40;
            }
            else if (tonelada == 4)
            {
                if (exigencia == "Alto")
                    return 30;
                else
                    return 50;
            }
            else
            {
                if (exigencia == "Alto")
                    return 40;
                else
                    return 60;
            }
        }
    }

    public class AdubacaoArrozCobertura
    {
        // Nitrogênio em cobertura (kg/ha)
        public double NCcoberturaArroz(double tonelada)
        {
            if (tonelada == 3)
                return 10;
            else if (tonelada == 4)
                return 20;
            else
                return 50;
        }
    }
}
