using System;

namespace Backend.Services
{
    public class CalculoCorrecaoSolo
    {
        // ============================================================
        // RESULTADO
        // ============================================================

        public class ResultadoCalculo
        {
            // Saturação que efetivamente foi utilizada no cálculo
            public double SaturacaoDesejada { get; set; }

            // ========================================================
            // RECOMENDAÇÃO POR HECTARE
            // ========================================================

            public double NecessidadeCalagem { get; set; }

            public double NecessidadeGessagem { get; set; }


            // ========================================================
            // RECOMENDAÇÃO PARA A ÁREA TOTAL
            // ========================================================

            public double NecessidadeCalagemTotal { get; set; }

            public double NecessidadeGessagemTotal { get; set; }
        }


        // ============================================================
        // SUGESTÃO DE SATURAÇÃO CONFORME EXIGÊNCIA
        //
        // Esta função NÃO faz o cálculo da calagem.
        // Ela apenas fornece o valor inicial que será apresentado
        // ao usuário no Front.
        //
        // Pouco exigente = 35%
        // Exigente       = 45%
        // Muito exigente  = 60%
        // ============================================================

        public double ObterSaturacaoDesejada(string exigencia)
        {
            if (string.IsNullOrWhiteSpace(exigencia))
            {
                throw new ArgumentException(
                    "A exigência da forrageira não foi informada.");
            }

            if (exigencia.Equals(
                "Pouco exigente",
                StringComparison.OrdinalIgnoreCase))
            {
                return 35;
            }

            if (exigencia.Equals(
                "Exigente",
                StringComparison.OrdinalIgnoreCase))
            {
                return 45;
            }

            if (exigencia.Equals(
                "Muito exigente",
                StringComparison.OrdinalIgnoreCase))
            {
                return 60;
            }

            throw new ArgumentException(
                $"Exigência desconhecida: {exigencia}");
        }


        // ============================================================
        // MÉTODO 1 - CALAGEM
        // ============================================================

        private double Calagem1(
            double ctcPh7,
            double argila,
            double caMg,
            double aluminio,
            double prnt)
        {
            if (prnt <= 0)
            {
                throw new ArgumentException(
                    "O PRNT deve ser maior que zero.");
            }

            double f = 100.0 / prnt;

            double cal;

            if (ctcPh7 > 4 &&
                argila > 15 &&
                caMg < 2)
            {
                cal =
                    ((2 * aluminio) + 2 - caMg) * f;
            }
            else if (ctcPh7 > 4 &&
                     argila > 15 &&
                     caMg > 2)
            {
                cal =
                    (2 * aluminio) * f;
            }
            else
            {
                double cal1 =
                    (2 * aluminio) * f;

                double cal2 =
                    (2 - caMg) * f;

                cal = Math.Max(cal1, cal2);
            }

            return Math.Max(0, cal);
        }


        // ============================================================
        // MÉTODO 2 - SATURAÇÃO POR BASES
        //
        // IMPORTANTE:
        // saturacaoDesejada é o valor que veio do usuário.
        //
        // Se o sistema sugeriu 45%, mas o usuário alterou para 55%,
        // este método recebe 55%.
        // ============================================================

        private double Calagem2(
            double saturacaoDesejada,
            double saturacaoAtual,
            double ctcPh7,
            double prnt)
        {
            if (prnt <= 0)
            {
                throw new ArgumentException(
                    "O PRNT deve ser maior que zero.");
            }

            double f = 100.0 / prnt;

            double cal =
                ((saturacaoDesejada - saturacaoAtual) / 100.0)
                * ctcPh7
                * f;

            return Math.Max(0, cal);
        }


        // ============================================================
        // ESCOLHE O MAIOR VALOR ENTRE OS DOIS MÉTODOS
        // ============================================================

        private double Calagem3(
            double saturacaoDesejada,
            double saturacaoAtual,
            double ctcPh7,
            double argila,
            double caMg,
            double aluminio,
            double prnt)
        {
            double resultado1 =
                Calagem1(
                    ctcPh7,
                    argila,
                    caMg,
                    aluminio,
                    prnt);

            double resultado2 =
                Calagem2(
                    saturacaoDesejada,
                    saturacaoAtual,
                    ctcPh7,
                    prnt);

            return Math.Max(
                resultado1,
                resultado2);
        }


        // ============================================================
        // CALAGEM FINAL
        //
        // Este cálculo continua sendo feito por hectare.
        // ============================================================

        private double CalagemFinal(
            double saturacaoDesejada,
            double saturacaoAtual,
            double ctcPh7,
            double argila,
            double caMg,
            double aluminio,
            double prnt,
            double superficie,
            double profundidade)
        {
            double cal =
                Calagem3(
                    saturacaoDesejada,
                    saturacaoAtual,
                    ctcPh7,
                    argila,
                    caMg,
                    aluminio,
                    prnt);

            double quantidade =
                cal *
                (superficie / 100.0) *
                (profundidade / 20.0);

            return Math.Max(
                0,
                quantidade);
        }


        // ============================================================
        // GESSAGEM
        //
        // Este cálculo continua sendo feito por hectare.
        // ============================================================

        private double Gessagem(
            double argila,
            double superficie,
            double profundidade,
            double calcio,
            double saturacaoAluminio)
        {
            if ((calcio * 10) < 4 || saturacaoAluminio > 40)
            {
                double q =
                    50 * argila;

                double quantidade =
                    q *
                    (superficie / 100.0) *
                    (profundidade / 20.0) /
                    10;

                return Math.Max(
                    0,
                    quantidade);
            }else
            
            {
            return 0;
            }
        }


        // ============================================================
        // MÉTODO PRINCIPAL
        //
        // O cálculo continua retornando a recomendação por hectare.
        //
        // A conversão para a área total é feita separadamente pelo
        // método AjustarParaArea().
        // ============================================================

        public ResultadoCalculo Calcular(
            double argila,
            double ctcPh7,
            double caMg,
            double aluminio,
            double saturacaoAtual,
            double saturacaoDesejada,
            double prnt,
            double superficieCalagem,
            double incorporacaoCalagem,
            double superficieGessagem,
            double incorporacaoGessagem,
            string exigencia,
            double calcio,
            double saturacaoAluminio)
        {
            // ========================================================
            // VALIDAÇÕES
            // ========================================================

            if (argila < 0)
            {
                throw new ArgumentException(
                    "A argila não pode ser negativa.");
            }

            if (ctcPh7 < 0)
            {
                throw new ArgumentException(
                    "A CTC pH 7 não pode ser negativa.");
            }

            if (caMg < 0)
            {
                throw new ArgumentException(
                    "Ca+Mg não pode ser negativo.");
            }

            if (aluminio < 0)
            {
                throw new ArgumentException(
                    "O alumínio não pode ser negativo.");
            }

            if (saturacaoAtual < 0)
            {
                throw new ArgumentException(
                    "A saturação atual não pode ser negativa.");
            }

            if (saturacaoAtual > 100)
            {
                throw new ArgumentException(
                    "A saturação atual não pode ser maior que 100%.");
            }

            if (saturacaoDesejada <= 0)
            {
                throw new ArgumentException(
                    "A saturação desejada deve ser maior que zero.");
            }

            if (saturacaoDesejada > 100)
            {
                throw new ArgumentException(
                    "A saturação desejada não pode ser maior que 100%.");
            }

            if (prnt <= 0)
            {
                throw new ArgumentException(
                    "O PRNT deve ser maior que zero.");
            }

            if (superficieCalagem < 0 ||
                incorporacaoCalagem < 0 ||
                superficieGessagem < 0 ||
                incorporacaoGessagem < 0)
            {
                throw new ArgumentException(
                    "Os valores de superfície e incorporação não podem ser negativos.");
            }


            // ========================================================
            // CALAGEM
            //
            // Resultado por hectare
            // ========================================================

            double necessidadeCalagem =
                CalagemFinal(
                    saturacaoDesejada,
                    saturacaoAtual,
                    ctcPh7,
                    argila,
                    caMg,
                    aluminio,
                    prnt,
                    superficieCalagem,
                    incorporacaoCalagem);


            // ========================================================
            // GESSAGEM
            //
            // Resultado por hectare
            // ========================================================

            double necessidadeGessagem =
                Gessagem(
                    argila,
                    superficieGessagem,
                    incorporacaoGessagem, calcio,
                    saturacaoAluminio);


            // ========================================================
            // RESULTADO
            // ========================================================

            return new ResultadoCalculo
            {
                SaturacaoDesejada =
                    Math.Round(
                        saturacaoDesejada,
                        2),

                // kg/ha
                NecessidadeCalagem =
                    Math.Round(
                        necessidadeCalagem,
                        2),

                // kg/ha
                NecessidadeGessagem =
                    Math.Round(
                        necessidadeGessagem,
                        2),

                // Ainda será calculado pelo AjustarParaArea()
                NecessidadeCalagemTotal = 0,

                NecessidadeGessagemTotal = 0
            };
        }


        // ============================================================
        // CONVERTER PARA A ÁREA DA ANÁLISE
        //
        // NÃO altera o cálculo agronômico.
        //
        // Apenas pega o resultado em kg/ha e multiplica pela área.
        //
        // Exemplo:
        //
        // 2.000 kg/ha × 10 ha = 20.000 kg
        // ============================================================

        public ResultadoCalculo AjustarParaArea(
            ResultadoCalculo resultado,
            double area)
        {
            if (resultado == null)
            {
                throw new ArgumentNullException(
                    nameof(resultado));
            }

            if (area <= 0)
            {
                throw new ArgumentException(
                    "A área deve ser maior que zero.");
            }

            resultado.NecessidadeCalagemTotal =
                Math.Round(
                    resultado.NecessidadeCalagem * area,
                    2);

            resultado.NecessidadeGessagemTotal =
                Math.Round(
                    resultado.NecessidadeGessagem * area,
                    2);

            return resultado;
        }
    }
}