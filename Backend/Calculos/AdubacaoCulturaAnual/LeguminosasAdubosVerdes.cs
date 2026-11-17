
namespace Backend.Services
{
    public class AdubacaoLeguminosasAdubosVerdesFundacao
    {
      
        // Fósforo (P2O5) na semeadura
        public double FLeguminosasAdubosVerdes(string exigencia)
        {
            if (exigencia == "Muito Baixo")
            {
                return 60;
               
            }
            else if (exigencia == "Baixo")
            {
                return 40;
            }
            else
            {
                return 20;
            }
        }

        // Potássio (K2O) na semeadura
        public double KLeguminosasAdubosVerdes(string exigencia)
        {           
            if (exigencia == "Baixo")
            {
                return 40;
            }
            else
            {
                return 20;
            }
        }
    }
        
}
