
using System;
using System.Collections.Generic;

/*precisa receber como parâmetros:
--Produtividade esperada (t/ha).
--Teor de argila (%), obtido da análise de solo.
--Potássio adequado: sim ou não, obtido da interpretação da análise.
--Plantio direto: sim ou não.
--Área irrigada: sim ou não.*/


namespace Backend.Services
{
    // =====================================================
    // MODELO DE APLICAÇÃO DE COBERTURA
    // =====================================================

    public class AplicacaoNitrogenioMilho
    {
        public string Epoca { get; set; } = "";
        public double Percentual { get; set; }
        public double DoseNitrogenio { get; set; }
        public double DosePotassio { get; set; }
    }

    // =====================================================
    // ADUBAÇÃO DE FUNDAÇÃO
    // Mantidas as regras originais
    // =====================================================

    public class AdubacaoMilhoFundacao
    {
        public double NMilho(double tonelada)
        {
            if (tonelada == 6)
                return 20;

            return 30;
        }

        public double PMilho(string exigencia, double tonelada)
        {
            if (tonelada == 6)
            {
                return exigencia == "Alto" ? 30 : 60;
            }
            else if (tonelada == 8)
            {
                return exigencia == "Alto" ? 40 : 80;
            }
            else if (tonelada == 10)
            {
                return exigencia == "Alto" ? 50 : 100;
            }
            else
            {
                return exigencia == "Alto" ? 60 : 120;
            }
        }

        public double KMilho(string exigencia, double tonelada)
        {
            if (tonelada == 6)
            {
                return exigencia == "Alto" ? 30 : 60;
            }
            else if (tonelada == 8)
            {
                return exigencia == "Alto" ? 40 : 60;
            }
            else if (tonelada == 10)
            {
                return exigencia == "Alto" ? 50 : 60;
            }
            else
            {
                return 60;
            }
        }
    }

    // =====================================================
    // ADUBAÇÃO DE COBERTURA
    // Mantidas as doses originais
    // =====================================================

    public class AdubacaoMilhoCobertura
    {
        public double NMilho(double tonelada)
        {
            if (tonelada == 6)
                return 40;

            if (tonelada == 8)
                return 70;

            if (tonelada == 10)
                return 130;

            return 180;
        }

        public double KMilho(double tonelada)
        {
            if (tonelada == 6)
                return 0;

            if (tonelada == 8)
                return 30;

            if (tonelada == 10)
                return 60;

            return 90;
        }
    }

    // =====================================================
    // PARCELAMENTO DE NITROGÊNIO E POTÁSSIO
    // =====================================================

    public class ParcelamentoNitrogenioMilho
    {
        public List<AplicacaoNitrogenioMilho> Calcular(
            double argila,
            double doseTotalN,
            double doseTotalK,
            bool potassioAdequado,
            bool plantioDireto,
            bool irrigado)
        {
            var aplicacoes =
                new List<AplicacaoNitrogenioMilho>();

            if (argila < 0 || argila > 100)
            {
                throw new ArgumentException(
                    "O teor de argila deve estar entre 0 e 100%.");
            }

            if (doseTotalN < 0 || doseTotalK < 0)
            {
                throw new ArgumentException(
                    "As doses de N e K não podem ser negativas.");
            }

            // O potássio em cobertura só é aplicado
            // se o teor extraível for considerado adequado.
            double kCobertura = potassioAdequado
                ? doseTotalK
                : 0;

            if (doseTotalN == 0 && kCobertura == 0)
                return aplicacoes;

            // =================================================
            // ÁREA IRRIGADA
            // Quatro parcelas iguais são um exemplo operacional.
            // A referência permite até quatro aplicações,
            // mas não define percentuais fixos.
            // =================================================

            if (irrigado && doseTotalN > 0)
            {
                Adicionar(
                    aplicacoes, doseTotalN, kCobertura,
                    "1ª aplicação de cobertura", 25);

                Adicionar(
                    aplicacoes, doseTotalN, 0,
                    "2ª aplicação de cobertura", 25);

                Adicionar(
                    aplicacoes, doseTotalN, 0,
                    "3ª aplicação de cobertura", 25);

                Adicionar(
                    aplicacoes, doseTotalN, 0,
                    "Até o florescimento (16 folhas)", 25);

                return aplicacoes;
            }

            // =================================================
            // SEM N: APLICAÇÃO DE K, SE INDICADA
            // =================================================

            if (doseTotalN == 0)
            {
                if (kCobertura > 0)
                {
                    aplicacoes.Add(
                        new AplicacaoNitrogenioMilho
                        {
                            Epoca = "Primeira cobertura",
                            Percentual = 100,
                            DoseNitrogenio = 0,
                            DosePotassio = kCobertura
                        });
                }

                return aplicacoes;
            }

            // =================================================
            // SOLO COM MAIS DE 15% DE ARGILA
            // =================================================

            if (argila > 15)
            {
                if (doseTotalN < 100)
                {
                    string epoca = plantioDireto
                        ? "4 a 6 folhas (alternativa no plantio direto)"
                        : "7 a 8 folhas";

                    Adicionar(
                        aplicacoes, doseTotalN, kCobertura,
                        epoca, 100);
                }
                else
                {
                    Adicionar(
                        aplicacoes, doseTotalN, kCobertura,
                        "4 a 6 folhas", 50);

                    Adicionar(
                        aplicacoes, doseTotalN, 0,
                        "8 a 10 folhas", 50);
                }

                return aplicacoes;
            }

            // =================================================
            // SOLO COM MENOS DE 15% DE ARGILA
            // =================================================

            if (argila < 15)
            {
                if (doseTotalN < 100)
                {
                    Adicionar(
                        aplicacoes, doseTotalN, kCobertura,
                        "4 a 6 folhas", 50);

                    Adicionar(
                        aplicacoes, doseTotalN, 0,
                        "8 a 10 folhas", 50);
                }
                else
                {
                    Adicionar(
                        aplicacoes, doseTotalN, kCobertura,
                        "4 a 6 folhas", 40);

                    Adicionar(
                        aplicacoes, doseTotalN, 0,
                        "8 a 10 folhas", 40);

                    Adicionar(
                        aplicacoes, doseTotalN, 0,
                        "10 a 12 folhas", 20);
                }

                return aplicacoes;
            }

            // =================================================
            // TEOR DE ARGILA EXATAMENTE IGUAL A 15%
            // =================================================

            throw new ArgumentException(
                "A referência técnica não define o parcelamento " +
                "para teor de argila exatamente igual a 15%.");
        }

        // =====================================================
        // MÉTODO AUXILIAR
        // Calcula a dose de cada aplicação
        // =====================================================

        private static void Adicionar(
            List<AplicacaoNitrogenioMilho> aplicacoes,
            double doseTotalN,
            double doseK,
            string epoca,
            double percentual)
        {
            aplicacoes.Add(
                new AplicacaoNitrogenioMilho
                {
                    Epoca = epoca,
                    Percentual = percentual,

                    DoseNitrogenio =
                        doseTotalN * percentual / 100.0,

                    DosePotassio = doseK
                });
        }
    }
}
