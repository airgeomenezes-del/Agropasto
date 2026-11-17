
using System.Collections.Generic;

namespace Backend.Transferencias
{
    public class RelatorioSimplexGeralPdfRequest
    {
        public List<RelatorioSimplexGeralFormulacaoDto> Formulacoes
        {
            get; set;
        } = new();
    }

    public class RelatorioSimplexGeralFormulacaoDto
    {
        public int Numero { get; set; }

        public List<RelatorioSimplexGeralFertilizanteDto>
            FertilizantesSelecionados
        { get; set; } = new();

        public RelatorioSimplexGeralExigenciaDto Exigencia
        {
            get; set;
        } = new();

        public double QuantidadeMaximaMistura { get; set; }

        public RelatorioSimplexGeralResultadoDto? Resultado
        {
            get; set;
        }
    }

    public class RelatorioSimplexGeralFertilizanteDto
    {
        public string Nome { get; set; } = "";

        public double N { get; set; }

        public double P { get; set; }

        public double K { get; set; }

        public double S { get; set; }

        public double Preco { get; set; }

        public double QuantidadeMinima { get; set; }

        public double QuantidadeMaxima { get; set; }
    }

    public class RelatorioSimplexGeralExigenciaDto
    {
        public double NMin { get; set; }

        public double NMax { get; set; }

        public double PMin { get; set; }

        public double PMax { get; set; }

        public double KMin { get; set; }

        public double KMax { get; set; }

        public double SMin { get; set; }

        public double SMax { get; set; }
    }

    public class RelatorioSimplexGeralResultadoDto
    {
        public string Status { get; set; } = "";

        public double CustoTotal { get; set; }

        public double QuantidadeTotal { get; set; }

        public double TotalN { get; set; }

        public double TotalP { get; set; }

        public double TotalK { get; set; }

        public double TotalS { get; set; }

        public List<RelatorioSimplexGeralItemResultadoDto>
            Fertilizantes
        { get; set; } = new();
    }

    public class RelatorioSimplexGeralItemResultadoDto
    {
        public string Nome { get; set; } = "";

        public double Quantidade { get; set; }

        public double Preco { get; set; }

        public double Custo { get; set; }
    }
}
