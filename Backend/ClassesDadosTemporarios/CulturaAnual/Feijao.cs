
using Backend.Services;
using Backend.Transferencias;

namespace Backend.ClassesDadosTemporarios.CulturaAnual
{
    public class FeijaoS
    {
        private readonly AdubacaoFeijaoService _adubacaoFeijao;

        public FeijaoS(AdubacaoFeijaoService adubacaoFeijao)
        {
            _adubacaoFeijao = adubacaoFeijao;
        }

        public AdubacaoFeijaoResultado ChamarAdubacaoFeijao(
            AdubacaoFeijaoRequest request,
            AnaliseQuimica analise,
            string interpretacaoFosforo,
            string interpretacaoPotassio)
        {
            ArgumentNullException.ThrowIfNull(request);
            ArgumentNullException.ThrowIfNull(analise);

            var dados = new AdubacaoFeijaoRequest
            {
                ExpectativaProducao = request.ExpectativaProducao,

                FosforoSolo = (double)analise.PMehlich,
                PotassioSolo = (double)analise.K,
                ArgilaPercentual = (double)(analise.Argila / 10.0),
                EnxofreSolo = (double)analise.S,

                InterpretacaoFosforo = interpretacaoFosforo,
                InterpretacaoPotassio = interpretacaoPotassio,

                PotencialRespostaN = request.PotencialRespostaN,
                GessagemRealizada = request.GessagemRealizada
            };

            return _adubacaoFeijao.Calcular(dados);
        }
    }
}
