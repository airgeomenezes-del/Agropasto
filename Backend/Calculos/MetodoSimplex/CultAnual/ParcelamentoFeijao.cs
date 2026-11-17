
namespace Backend.Services
{
    public class AdubacaoFeijaoRequest
    {
        public double ExpectativaProducao { get; set; }

        // Dados da análise de solo
        public double FosforoSolo { get; set; }
        public double PotassioSolo { get; set; }
        public double ArgilaPercentual { get; set; }
        public double EnxofreSolo { get; set; }

        // Classificações obtidas pelo interpretador do Supabase
        public string InterpretacaoFosforo { get; set; } = "";
        public string InterpretacaoPotassio { get; set; } = "";

        // Alto, Normal ou Baixo
        public string PotencialRespostaN { get; set; } = "Normal";

        public bool GessagemRealizada { get; set; }
    }

    public class AdubacaoFeijaoResultado
    {
        public double ProducaoEsperada { get; set; }

        public double NSemeadura { get; set; }
        public double PSemeadura { get; set; }
        public double KSemeadura { get; set; }

        public double NCobertura { get; set; }
        public double KCobertura { get; set; }

        public double SAplicar { get; set; }

        public double NTotal { get; set; }
        public double KTotal { get; set; }

        public string ParcelamentoN { get; set; } = "";
        public string ParcelamentoK { get; set; } = "";
        public string ObservacaoEnxofre { get; set; } = "";
    }

    public class AdubacaoFeijaoService
    {
        private readonly AdubacaoFeijaoFundacao _fundacao;
        private readonly AdubacaoFeijaoCobertura _cobertura;

        public AdubacaoFeijaoService()
        {
            _fundacao = new AdubacaoFeijaoFundacao();
            _cobertura = new AdubacaoFeijaoCobertura();
        }

        public AdubacaoFeijaoResultado Calcular(
            AdubacaoFeijaoRequest dados)
        {
            if (dados == null)
                throw new ArgumentNullException(nameof(dados));

            if (dados.ExpectativaProducao <= 0)
                throw new ArgumentException(
                    "A expectativa de produção deve ser positiva.");

            if (dados.ExpectativaProducao < 3)
                throw new ArgumentException(
                    "Para produção inferior a 3 t/ha, " +
                    "utilize a recomendação de adubação corretiva " +
                    "ou corretiva gradual para fósforo e potássio.");

            if (dados.ArgilaPercentual < 0 ||
                dados.ArgilaPercentual > 100)
                throw new ArgumentException(
                    "O teor de argila deve estar entre 0 e 100%.");

            if (string.IsNullOrWhiteSpace(dados.InterpretacaoFosforo) ||
                string.IsNullOrWhiteSpace(dados.InterpretacaoPotassio))
                throw new ArgumentException(
                    "As interpretações de fósforo e potássio são obrigatórias.");

            double producao = dados.ExpectativaProducao;

            // Semeadura
            double nSemeadura = _fundacao.Nfeijao();

            double pSemeadura = _fundacao.Ffeijao(
                dados.InterpretacaoFosforo, producao);

            double kTotal = _fundacao.Kfeijao(
                dados.InterpretacaoPotassio, producao);

            // Cobertura
            double nCobertura =
                _cobertura.NCcoberturaFeijao(producao);

            // Ajuste do nitrogênio pelo potencial de resposta
            switch (dados.PotencialRespostaN.Trim().ToLowerInvariant())
            {
                case "alto":
                    nSemeadura *= 1.20;
                    nCobertura *= 1.20;
                    break;

                case "baixo":
                    nSemeadura *= 0.60;
                    nCobertura *= 0.60;
                    break;

                case "normal":
                    break;

                default:
                    throw new ArgumentException(
                        "Potencial de resposta ao N inválido.");
            }

            // Parcelamento do potássio
            double kSemeadura;
            double kCobertura;

            if (kTotal > 60)
            {
                kSemeadura = kTotal / 2.0;
                kCobertura = kTotal / 2.0;
            }
            else
            {
                kSemeadura = kTotal;
                kCobertura = 0;
            }

            // Enxofre: depende da interpretação real do solo.
            // Não presumir deficiência apenas pelo valor numérico.
            double sAplicar = 0;

            string observacaoEnxofre =
                !dados.GessagemRealizada
                ? "Verificar a interpretação do enxofre. " +
                  "Se houver deficiência e não tiver ocorrido " +
                  "gessagem, aplicar 20 kg/ha de S."
                : "Verificar a necessidade de enxofre conforme " +
                  "a interpretação da análise.";

            return new AdubacaoFeijaoResultado
            {
                ProducaoEsperada = producao,

                NSemeadura = nSemeadura,
                PSemeadura = pSemeadura,
                KSemeadura = kSemeadura,

                NCobertura = nCobertura,
                KCobertura = kCobertura,

                SAplicar = sAplicar,

                NTotal = nSemeadura + nCobertura,
                KTotal = kTotal,

                ParcelamentoN =
                    dados.ArgilaPercentual < 15
                    ? "Parcelar: 50% aos 10 dias após a emergência " +
                      "e 50% no início dos botões florais."
                    : "Aplicar no início dos botões florais, " +
                      "cerca de 30 dias após a emergência.",

                ParcelamentoK =
                    kTotal > 60
                    ? "Metade na semeadura e metade em cobertura, " +
                      "ou aplicação total a lanço em pré-semeadura."
                    : "Aplicação total na semeadura.",

                ObservacaoEnxofre = observacaoEnxofre
            };
        }
    }

}
