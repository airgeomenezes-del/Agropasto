using Agropasto.Caches;
using Backend.Transferencias;

namespace Backend.Services
{
    public class RecomendacaoAdubacaoService
    {
        private readonly ForrageirasSupabase _forrageiras;
        private readonly SupabaseService _supabase;
        private readonly CorrecaoSoloSupabase _correcaoSolo;
        private readonly RecomendacaoAdubacaoCalculo _calculos;


        public RecomendacaoAdubacaoService(
        ForrageirasSupabase forrageiras,
        SupabaseService supabase,
        CorrecaoSoloSupabase correcaoSolo)
        {
            _forrageiras = forrageiras;
            _supabase = supabase;
            _correcaoSolo = correcaoSolo;
            _calculos = new RecomendacaoAdubacaoCalculo();
        }


        // ============================================================
        // GERAR RECOMENDAÇÃO
        // ============================================================

        public async Task<RecomendacaoAdubacaoResultado>
            GerarRecomendacao(
                int analiseId,
                int forrageiraId,
                string usuarioId,
                string sistema)
        {
            // ========================================================
            // 1. BUSCAR FORRAGEIRA
            // ========================================================

            var forrageira =
                await _forrageiras.BuscarForrageira(
                    forrageiraId);

            if (forrageira == null)
                throw new Exception(
                    "Forrageira não encontrada.");


            // ========================================================
            // 2. BUSCAR INTERPRETAÇÃO DA ANÁLISE
            // ========================================================

            var interpretacao =
                await _forrageiras.BuscarInterpretacao(
                    analiseId,
                    usuarioId);

            if (interpretacao == null)
                throw new Exception(
                    "Interpretação da análise não encontrada.");


            // ========================================================
            // 3. BUSCAR ANÁLISE
            // ========================================================

            var analise =
                await BuscarAnalise(
                    analiseId,
                    usuarioId);

            if (analise == null)
                throw new Exception(
                    "Análise de solo não encontrada.");


            // ========================================================
            // 4. PEGAR ÁREA DA ANÁLISE
            // ========================================================

            if (!analise.area.HasValue ||
                analise.area.Value <= 0)
            {
                throw new Exception(
                    "A área da análise de solo não foi informada " +
                    "ou é inválida.");
            }

            double area =
                analise.area.Value;


            // ========================================================
            // 5. BUSCAR CORREÇÃO DE SOLO
            // ========================================================

            var correcao =
                await _correcaoSolo.BuscarCorrecaoSolo(
                 analiseId,
                 usuarioId);

            if (correcao == null)
                throw new Exception(
                    "Correção de solo não encontrada para esta análise.");


            // ========================================================
            // 6. VALIDAR CALAGEM E GESSAGEM
            // ========================================================

            if (correcao.necessidade_calagem_total < 0)
            {
                throw new Exception(
                    "A necessidade de calagem não pode ser negativa.");
            }

            if (correcao.necessidade_gessagem_total < 0)
            {
                throw new Exception(
                    "A necessidade de gessagem não pode ser negativa.");
            }


            // ========================================================
            // 7. EXIGÊNCIA DA FORRAGEIRA
            // ========================================================

            string exigencia =
                forrageira.exigencia;


            // ========================================================
            // 8. CALCULAR RECOMENDAÇÃO POR HECTARE
            // ========================================================

            double nitrogenioHa =
                _calculos.Nitrogenio(
                    interpretacao.MO,
                    exigencia);


            double fosforoHa =
                _calculos.Fosforo(
                    analise.Argila,
                    exigencia,
                    interpretacao.P_Sequeiro_Interpretacao);


            double potassioHa =
                _calculos.Potassio(
                    interpretacao.CTCTpH7,
                    interpretacao.K,
                    sistema);


            double enxofreHa =
                _calculos.Enxofre(
                    analise.Argila,
                    interpretacao.S_Interpretacao);


            // ========================================================
            // 9. AJUSTAR N/P/K/S PELA ÁREA
            // ========================================================

            double nitrogenioTotal =
                nitrogenioHa * area;

            double fosforoTotal =
                fosforoHa * area;

            double potassioTotal =
                potassioHa * area;

            double enxofreTotal =
                enxofreHa * area;


            // ========================================================
            // 10. MONTAR RESULTADO FINAL
            // ========================================================

            var resultado =
    new RecomendacaoAdubacaoResultado
    {
        AnaliseId =
            analiseId,

        ForrageiraId =
            forrageira.id,

        Cliente =
            interpretacao.Cliente ?? "",

        Grupo =
            forrageira.grupo,

        Forrageira =
            forrageira.forrageira,

        Exigencia =
            exigencia,

        Sistema =
            sistema,

        Area =
            Math.Round(
                area,
                2),

        // CORREÇÃO DO SOLO
        NecessidadeCalagem =
            Math.Round(
                correcao.necessidade_calagem_total,
                2),

        NecessidadeGessagem =
            Math.Round(
                correcao.necessidade_gessagem_total,
                2),
        Prnt =
             Math.Round(
                correcao.prnt,
                2),

        // ADUBAÇÃO
        Nitrogenio =
            Math.Round(
                nitrogenioTotal,
                2),

        Fosforo =
            Math.Round(
                fosforoTotal,
                2),

        Potassio =
            Math.Round(
                potassioTotal,
                2),

        Enxofre =
            Math.Round(
                enxofreTotal,
                2)
    };


            // ========================================================
            // 11. SALVAR RECOMENDAÇÃO COMPLETA
            // ========================================================

            await _supabase.SalvarRecomendacaoAdubacao(
                resultado,
                analise,
                correcao,
                usuarioId);

                       


            // ========================================================
            // 13. DEVOLVER RESULTADO
            // ========================================================

            return resultado;
        }


        // ============================================================
        // BUSCAR ANÁLISE
        // ============================================================

        private async Task<AnaliseQuimica?> BuscarAnalise(
            int analiseId,
            string usuarioId)
        {
            return await _supabase.BuscarAnalise(
                analiseId,
                usuarioId);
        }
    }
}