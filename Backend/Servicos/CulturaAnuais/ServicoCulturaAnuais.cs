
namespace Backend.Services
{
    public class CulturaAnualDto
    {
        public int Id { get; set; }

        public string Nome { get; set; } = string.Empty;

        public double SaturacaoDesejada { get; set; }
    }

    public class CulturasAnuaisService
    {
        private readonly List<CulturaAnualDto> _culturas = new()
        {
            new CulturaAnualDto
            {
                Id = 1,
                Nome = "Milho",
                SaturacaoDesejada = 60
            },

            new CulturaAnualDto
            {
                Id = 2,
                Nome = "Feijão",
                SaturacaoDesejada = 60
            },

            new CulturaAnualDto
            {
                Id = 3,
                Nome = "Arroz",
                SaturacaoDesejada = 60
            },

            new CulturaAnualDto
            {
                Id = 4,
                Nome = "Melancia",
                SaturacaoDesejada = 60
            },

            new CulturaAnualDto
            {
                Id = 5,
                Nome = "Soja",
                SaturacaoDesejada = 60
            },

            new CulturaAnualDto
            {
                Id = 6,
                Nome = "Leguminosas e Adubos Verdes",
                SaturacaoDesejada = 60
            },

            new CulturaAnualDto
            {
                Id = 7,
                Nome = "Mandioca",
                SaturacaoDesejada = 30
            },

            new CulturaAnualDto
            {
                Id = 8,
                Nome = "Milheto",
                SaturacaoDesejada = 60
            },

            new CulturaAnualDto
            {
                Id = 9,
                Nome = "Algodão",
                SaturacaoDesejada = 50
            },

            new CulturaAnualDto
            {
                Id = 10,
                Nome = "Sorgo",
                SaturacaoDesejada = 60
            }
        };

        public List<CulturaAnualDto> Listar()
        {
            return _culturas
                .Select(c => new CulturaAnualDto
                {
                    Id = c.Id,
                    Nome = c.Nome,
                    SaturacaoDesejada = c.SaturacaoDesejada
                })
                .ToList();
        }

        public CulturaAnualDto? ObterPorId(int id)
        {
            var cultura = _culturas.FirstOrDefault(c => c.Id == id);

            if (cultura == null)
                return null;

            return new CulturaAnualDto
            {
                Id = cultura.Id,
                Nome = cultura.Nome,
                SaturacaoDesejada = cultura.SaturacaoDesejada
            };
        }
    }
}
