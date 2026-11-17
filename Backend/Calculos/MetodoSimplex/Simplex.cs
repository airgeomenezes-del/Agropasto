using Google.OrTools.LinearSolver;
using Agropasto.Caches;

namespace Backend.Services
{
    public class FormulacaoService
    {
        public FormulacaoResultado Calcular(SimplexEntrada entrada)
        {
            var resultado = new FormulacaoResultado();

            // ============================================================
            // VALIDAÇÕES INICIAIS
            // ============================================================

            if (entrada == null)
            {
                resultado.Status = "Dados da formulação não informados.";
                return resultado;
            }

            if (entrada.Fertilizantes == null ||
                entrada.Fertilizantes.Count == 0)
            {
                resultado.Status = "Nenhum fertilizante informado.";
                return resultado;
            }

            if (entrada.Exigencia == null)
            {
                resultado.Status = "As exigências de nutrientes não foram informadas.";
                return resultado;
            }

            if (entrada.QuantidadeMaximaMistura <= 0)
            {
                resultado.Status =
                    "Quantidade máxima da mistura deve ser maior que zero.";

                return resultado;
            }

            // ============================================================
            // VALIDAÇÃO DAS EXIGÊNCIAS
            // ============================================================

            if (entrada.Exigencia.NMax <
                entrada.Exigencia.NMin)
            {
                resultado.Status =
                    "O N máximo não pode ser menor que o N mínimo.";

                return resultado;
            }

            if (entrada.Exigencia.PMax <
                entrada.Exigencia.PMin)
            {
                resultado.Status =
                    "O P máximo não pode ser menor que o P mínimo.";

                return resultado;
            }

            if (entrada.Exigencia.KMax <
                entrada.Exigencia.KMin)
            {
                resultado.Status =
                    "O K máximo não pode ser menor que o K mínimo.";

                return resultado;
            }

            if (entrada.Exigencia.SMax <
                entrada.Exigencia.SMin)
            {
                resultado.Status =
                    "O S máximo não pode ser menor que o S mínimo.";

                return resultado;
            }

            if (entrada.Exigencia.NMin < 0 ||
                entrada.Exigencia.PMin < 0 ||
                entrada.Exigencia.KMin < 0 ||
                entrada.Exigencia.SMin < 0)
            {
                resultado.Status =
                    "As exigências mínimas não podem ser negativas.";

                return resultado;
            }

            // ============================================================
            // CRIA O SOLVER
            // ============================================================

            Solver solver =
                Solver.CreateSolver("GLOP");

            if (solver == null)
            {
                resultado.Status =
                    "Não foi possível criar o solver OR-Tools.";

                return resultado;
            }

            int quantidadeFertilizantes =
                entrada.Fertilizantes.Count;

            Variable[] quantidades =
                new Variable[quantidadeFertilizantes];

            // ============================================================
            // CRIA AS VARIÁVEIS DOS FERTILIZANTES
            // ============================================================

            for (int i = 0;
                 i < quantidadeFertilizantes;
                 i++)
            {
                var fertilizante =
                    entrada.Fertilizantes[i];

                if (fertilizante == null)
                {
                    resultado.Status =
                        $"Fertilizante inválido na posição {i}.";

                    return resultado;
                }

                if (string.IsNullOrWhiteSpace(
                    fertilizante.Nome))
                {
                    resultado.Status =
                        $"O fertilizante da posição {i} não possui nome.";

                    return resultado;
                }

                if (fertilizante.Preco < 0)
                {
                    resultado.Status =
                        $"Preço inválido para {fertilizante.Nome}.";

                    return resultado;
                }

                if (fertilizante.N < 0 ||
                    fertilizante.P < 0 ||
                    fertilizante.K < 0 ||
                    fertilizante.S < 0)
                {
                    resultado.Status =
                        $"Os teores de nutrientes de {fertilizante.Nome} não podem ser negativos.";

                    return resultado;
                }

                if (fertilizante.QuantidadeMinima < 0)
                {
                    resultado.Status =
                        $"Quantidade mínima inválida para {fertilizante.Nome}.";

                    return resultado;
                }

                if (fertilizante.QuantidadeMaxima <
                    fertilizante.QuantidadeMinima)
                {
                    resultado.Status =
                        $"Quantidade máxima menor que a mínima para {fertilizante.Nome}.";

                    return resultado;
                }

                quantidades[i] =
                    solver.MakeNumVar(
                        fertilizante.QuantidadeMinima,
                        fertilizante.QuantidadeMaxima,
                        $"Q_{i}"
                    );
            }

            // ============================================================
            // FUNÇÃO OBJETIVO
            // MINIMIZAR O CUSTO
            // ============================================================

            Objective objetivo =
                solver.Objective();

            for (int i = 0;
                 i < quantidadeFertilizantes;
                 i++)
            {
                objetivo.SetCoefficient(
                    quantidades[i],
                    entrada.Fertilizantes[i].Preco
                );
            }

            objetivo.SetMinimization();

            // ============================================================
            // RESTRIÇÃO DE QUANTIDADE TOTAL DA MISTURA
            // ============================================================

            Constraint quantidadeTotal =
                solver.MakeConstraint(
                    0,
                    entrada.QuantidadeMaximaMistura,
                    "QuantidadeTotal"
                );

            for (int i = 0;
                 i < quantidadeFertilizantes;
                 i++)
            {
                quantidadeTotal.SetCoefficient(
                    quantidades[i],
                    1
                );
            }

            // ============================================================
            // RESTRIÇÕES DE N, P, K E S
            // ============================================================

            Constraint restricaoN =
                solver.MakeConstraint(
                    entrada.Exigencia.NMin,
                    entrada.Exigencia.NMax,
                    "N"
                );

            Constraint restricaoP =
                solver.MakeConstraint(
                    entrada.Exigencia.PMin,
                    entrada.Exigencia.PMax,
                    "P"
                );

            Constraint restricaoK =
                solver.MakeConstraint(
                    entrada.Exigencia.KMin,
                    entrada.Exigencia.KMax,
                    "K"
                );

            Constraint restricaoS =
                solver.MakeConstraint(
                    entrada.Exigencia.SMin,
                    entrada.Exigencia.SMax,
                    "S"
                );

            for (int i = 0;
                 i < quantidadeFertilizantes;
                 i++)
            {
                var fertilizante =
                    entrada.Fertilizantes[i];

                restricaoN.SetCoefficient(
                    quantidades[i],
                    fertilizante.N
                );

                restricaoP.SetCoefficient(
                    quantidades[i],
                    fertilizante.P
                );

                restricaoK.SetCoefficient(
                    quantidades[i],
                    fertilizante.K
                );

                restricaoS.SetCoefficient(
                    quantidades[i],
                    fertilizante.S
                );
            }

            // ============================================================
            // EXECUTA O SOLVER
            // ============================================================

            Solver.ResultStatus status =
                solver.Solve();

            if (status != Solver.ResultStatus.OPTIMAL)
            {
                resultado.Status =
                    "Não foi encontrada uma solução ótima.";

                return resultado;
            }

            resultado.Status = "Ótimo";

            // ============================================================
            // RESULTADOS
            // ============================================================

            double totalN = 0;
            double totalP = 0;
            double totalK = 0;
            double totalS = 0;

            double custoTotal = 0;
            double quantidadeTotalFinal = 0;

            for (int i = 0;
                 i < quantidadeFertilizantes;
                 i++)
            {
                var fertilizante =
                    entrada.Fertilizantes[i];

                double quantidade =
                    quantidades[i].SolutionValue();

                // Evita valores muito pequenos causados
                // por precisão numérica do solver.
                if (Math.Abs(quantidade) < 0.000001)
                    quantidade = 0;

                double n =
                    quantidade * fertilizante.N;

                double p =
                    quantidade * fertilizante.P;

                double k =
                    quantidade * fertilizante.K;

                double s =
                    quantidade * fertilizante.S;

                double custo =
                    quantidade * fertilizante.Preco;

                totalN += n;
                totalP += p;
                totalK += k;
                totalS += s;

                custoTotal += custo;

                quantidadeTotalFinal +=
                    quantidade;

                resultado.Fertilizantes.Add(
                    new FertilizanteResultado
                    {
                        Nome = fertilizante.Nome,
                        Quantidade =
                            Math.Round(
                                quantidade,
                                4)
                    }
                );
            }

            // ============================================================
            // ARREDONDAMENTO FINAL
            // ============================================================

            resultado.QuantidadeTotal =
                Math.Round(
                    quantidadeTotalFinal,
                    4);

            resultado.TotalN =
                Math.Round(
                    totalN,
                    4);

            resultado.TotalP =
                Math.Round(
                    totalP,
                    4);

            resultado.TotalK =
                Math.Round(
                    totalK,
                    4);

            resultado.TotalS =
                Math.Round(
                    totalS,
                    4);

            resultado.CustoTotal =
                Math.Round(
                    custoTotal,
                    4);

            return resultado;
        }
    }
}