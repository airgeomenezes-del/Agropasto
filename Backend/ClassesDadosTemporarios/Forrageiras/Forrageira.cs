namespace Agropasto.Caches
{
    //pega a forrageira do banco de dados
    public class Forrageira
    {
        public int id { get; set; }

        public string grupo { get; set; } = "";

        public string forrageira { get; set; } = "";

        public string exigencia { get; set; } = "";
    }
}