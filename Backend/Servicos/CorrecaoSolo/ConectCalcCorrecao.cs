
using Agropasto.Caches;
using Backend.Transferencias;

namespace Backend.Services
{
    public class CorrecaoSoloService
    {
        private readonly CalculoCorrecaoSolo _calculo;
        private readonly SupabaseService _supabase;
        private readonly ForrageirasSupabase _forrageiras;
        private readonly CorrecaoSoloSupabase _correcaoSolo;
        private readonly CulturasAnuaisService _culturasAnuais;

        public CorrecaoSoloService(
            CalculoCorrecaoSolo calculo,
            SupabaseService supabase,
            ForrageirasSupabase forrageiras,
            CorrecaoSoloSupabase correcaoSolo,
            CulturasAnuaisService culturasAnuais)
        {
            _calculo = calculo;
            _supabase = supabase;
            _forrageiras = forrageiras;
            _correcaoSolo = correcaoSolo;
            _culturasAnuais = culturasAnuais;
        }

        public async Task<CorrecaoSolo?> Calcular(
            int analiseId,
            string usuarioId,
            int forrageiraId,
            int culturaAnualId,
            double saturacaoDesejada,
            double prnt,
            double superficieCalagem,
            double incorporacaoCalagem,
            double superficieGessagem,
            double incorporacaoGessagem)
        {
            // =====================================================
            // 1. VALIDAR A OPÇÃO SELECIONADA
            // =====================================================

            bool temForrageira = forrageiraId > 0;
            bool temCultura = culturaAnualId > 0;

            if (temForrageira == temCultura)
            {
                throw new ArgumentException(
                    "Selecione uma forrageira ou uma cultura anual.");
            }

            string grupo;
            string nomeCultivo;
            string exigencia;

            if (temForrageira)
            {
                var forrageira =
                    await _forrageiras.BuscarForrageira(forrageiraId);

                if (forrageira == null)
                {
                    throw new ArgumentException(
                        "A forrageira selecionada não foi encontrada.");
                }

                grupo = forrageira.grupo;
                nomeCultivo = forrageira.forrageira;
                exigencia = forrageira.exigencia;
            }
            else
            {
                var cultura =
                    _culturasAnuais.ObterPorId(culturaAnualId);

                if (cultura == null)
                {
                    throw new ArgumentException(
                        "A cultura anual selecionada não foi encontrada.");
                }

                grupo = "Cultura anual";
                nomeCultivo = cultura.Nome;
                exigencia = "Cultura anual";

                // Saturação cadastrada é a sugestão inicial exibida
                // pelo frontend. O valor editado é recebido abaixo
                // e validado antes de calcular.
            }

            if (saturacaoDesejada <= 0 ||
                saturacaoDesejada > 100)
            {
                throw new ArgumentException(
                    "A saturação desejada deve estar entre 0 e 100%.");
            }

            if (prnt <= 0 || prnt > 100)
            {
                throw new ArgumentException(
                    "O PRNT deve ser maior que zero e não pode ultrapassar 100%.");
            }

            // =====================================================
            // 2. BUSCAR A ANÁLISE DO USUÁRIO
            // =====================================================

            var analise = await _supabase.BuscarAnalise(
                analiseId,
                usuarioId);

            if (analise == null)
                return null;

            if (!analise.area.HasValue || analise.area.Value <= 0)
            {
                throw new ArgumentException(
                    "A área da análise não foi informada ou é inválida.");
            }

            double area = analise.area.Value;

            // =====================================================
            // 3. BUSCAR A INTERPRETAÇÃO DA ANÁLISE
            // =====================================================

            var interpretacao =
                await _supabase.BuscarInterpretacao(
                    analiseId,
                    usuarioId);

            if (interpretacao == null)
                return null;

            // =====================================================
            // 4. DADOS DA ANÁLISE
            // =====================================================

            double argila =
                Convert.ToDouble(analise.Argila);

            double caMg =
                Convert.ToDouble(analise.Ca) +
                Convert.ToDouble(analise.Mg);

            double aluminio =
                Convert.ToDouble(analise.Al);

            double calcio =
                Convert.ToDouble(analise.Ca);

            // =====================================================
            // 5. DADOS DA INTERPRETAÇÃO
            // =====================================================

            double ctcPh7 =
                Convert.ToDouble(interpretacao.CTCTpH7);

            double saturacaoAtual =
                Convert.ToDouble(interpretacao.V);

            double saturacaoAluminio =
                Convert.ToDouble(interpretacao.M);

            // =====================================================
            // 6. CALCULAR CALAGEM E GESSAGEM POR HECTARE
            // =====================================================

            var resultado = _calculo.Calcular(
                argila: argila,
                ctcPh7: ctcPh7,
                caMg: caMg,
                aluminio: aluminio,
                saturacaoAtual: saturacaoAtual,
                saturacaoDesejada: saturacaoDesejada,
                exigencia: exigencia,
                prnt: prnt,
                superficieCalagem: superficieCalagem,
                incorporacaoCalagem: incorporacaoCalagem,
                superficieGessagem: superficieGessagem,
                incorporacaoGessagem: incorporacaoGessagem,
                calcio: calcio,
                saturacaoAluminio: saturacaoAluminio
            );

            // =====================================================
            // 7. CONVERTER PARA A ÁREA TOTAL
            // =====================================================

            resultado = _calculo.AjustarParaArea(
                resultado,
                area);

            // =====================================================
            // 8. MONTAR O REGISTRO
            // Reutiliza os campos atuais de CorrecaoSolo
            // =====================================================

            var correcao = new CorrecaoSolo
            {
                usuario_id = usuarioId,
                analise_id = analise.id,
                cliente = analise.cliente,

                grupo = grupo,
                forrageira = nomeCultivo,
                exigencia = exigencia,

                saturacao_desejada =
                    resultado.SaturacaoDesejada,

                prnt = prnt,

                superficie_calagem = superficieCalagem,
                incorporacao_calagem = incorporacaoCalagem,
                superficie_gessagem = superficieGessagem,
                incorporacao_gessagem = incorporacaoGessagem,

                necessidade_calagem =
                    resultado.NecessidadeCalagem,

                necessidade_gessagem =
                    resultado.NecessidadeGessagem,

                necessidade_calagem_total =
                    resultado.NecessidadeCalagemTotal,

                necessidade_gessagem_total =
                    resultado.NecessidadeGessagemTotal,

                data_criacao = DateTime.UtcNow
            };

            // =====================================================
            // 9. SALVAR NO SUPABASE
            // =====================================================

            var correcaoSalva =
                await _correcaoSolo.SalvarCorrecao(correcao);

            return correcaoSalva;
        }
    }
}
