namespace Backend.Services
{
    public class RecomendacaoAdubacaoCalculo
    {
        // ============================================================
        // NITROGÊNIO
        // kg/ha de N
        //
        // a = Matéria Orgânica
        // b = Exigência da cultura
        // ============================================================

        public double Nitrogenio(
            double materiaOrganica,
            string exigencia)
        {
            if (materiaOrganica < 1.6)
            {
                if (exigencia == "Pouco exigente")
                    return 40;

                if (exigencia == "Exigente")
                    return 45;

                return 50;
            }

            if (exigencia == "Pouco exigente")
                return 25;

            if (exigencia == "Exigente")
                return 30;

            return 35;
        }


        // ============================================================
        // FÓSFORO
        // kg/ha de P2O5
        //
        // a = Argila / 10
        // b = Exigência da planta
        // c = Interpretação do fósforo
        // ============================================================

        public double Fosforo(
            double? argila,
            string exigencia,
            string? interpretacao)
        {
            // --------------------------------------------------------
            // VALIDAÇÃO DA ARGILA
            // --------------------------------------------------------

            if (!argila.HasValue)
            {
                throw new Exception(
                    "O valor de argila da análise não foi informado.");
            }

            double a = argila.Value / 10.0;


            // ========================================================
            // MUITO BAIXO
            // ========================================================

            if (interpretacao == "Muito Baixo")
            {
                // ----------------------------------------------------
                // Pouco exigente
                // ----------------------------------------------------

                if (exigencia == "Pouco exigente")
                {
                    if (a <= 15)
                        return 40;

                    if (a <= 35)
                        return 60;

                    if (a <= 60)
                        return 90;

                    return 120;
                }


                // ----------------------------------------------------
                // Exigente
                // ----------------------------------------------------

                if (exigencia == "Exigente")
                {
                    if (a <= 15)
                        return 70;

                    if (a <= 35)
                        return 90;

                    if (a <= 60)
                        return 140;

                    return 180;
                }


                // ----------------------------------------------------
                // Muito exigente
                // ----------------------------------------------------

                if (a <= 15)
                    return 80;

                if (a <= 35)
                    return 120;

                if (a <= 60)
                    return 180;

                return 240;
            }


            // ========================================================
            // BAIXO
            // ========================================================

            if (interpretacao == "Baixo")
            {
                // ----------------------------------------------------
                // Pouco exigente
                // ----------------------------------------------------

                if (exigencia == "Pouco exigente")
                {
                    if (a <= 15)
                        return 30;

                    if (a <= 35)
                        return 45;

                    if (a <= 60)
                        return 70;

                    return 90;
                }


                // ----------------------------------------------------
                // Exigente
                // ----------------------------------------------------

                if (exigencia == "Exigente")
                {
                    if (a <= 15)
                        return 50;

                    if (a <= 35)
                        return 70;

                    if (a <= 60)
                        return 105;

                    return 135;
                }


                // ----------------------------------------------------
                // Muito exigente
                // ----------------------------------------------------

                if (a <= 15)
                    return 55;

                if (a <= 35)
                    return 75;

                if (a <= 60)
                    return 120;

                return 150;
            }


            // ========================================================
            // MÉDIO
            // ========================================================

            if (interpretacao == "Medio")
            {
                // ----------------------------------------------------
                // Pouco exigente
                // ----------------------------------------------------

                if (exigencia == "Pouco exigente")
                {
                    if (a <= 15)
                        return 20;

                    if (a <= 35)
                        return 30;

                    if (a <= 60)
                        return 45;

                    return 60;
                }


                // ----------------------------------------------------
                // Exigente
                // ----------------------------------------------------

                if (exigencia == "Exigente")
                {
                    if (a <= 15)
                        return 35;

                    if (a <= 35)
                        return 45;

                    if (a <= 60)
                        return 70;

                    return 90;
                }


                // ----------------------------------------------------
                // Muito exigente
                // ----------------------------------------------------

                if (a <= 15)
                    return 40;

                if (a <= 35)
                    return 60;

                if (a <= 60)
                    return 90;

                return 120;
            }


            // ========================================================
            // ADEQUADO
            // ========================================================
            //
            // Se o fósforo está adequado, não há recomendação
            // adicional de P2O5 pelo cálculo atual.
            // ========================================================

            if (interpretacao == "Adequado")
            {
                return 0;
            }


            // ========================================================
            // MUITO ALTO / OUTRAS INTERPRETAÇÕES
            // ========================================================
            //
            // Não há recomendação definida para essas classificações
            // na tabela atual.
            // ========================================================

            return 0;
        }


        // ============================================================
        // POTÁSSIO
        // kg/ha de K2O
        //
        // a = CTC pH 7
        // b = Potássio
        // c = Potássio em mg/dm³
        // d = Solteira / Consorciada
        // ============================================================

        public double Potassio(
            double ctcPh7,
            double potassio,
            string sistema)
        {
            double c = potassio * 391;


            // ========================================================
            // CONSORCIADA
            // ========================================================

            if (sistema == "Consorciada")
            {
                if (ctcPh7 <= 4)
                {
                    if (c < 15)
                        return 60;

                    if (c <= 40)
                        return 40;

                    return 30;
                }


                if (c < 25)
                    return 60;

                if (c <= 50)
                    return 40;

                return 30;
            }


            // ========================================================
            // SOLTEIRA
            // ========================================================

            if (ctcPh7 <= 4)
            {
                if (c < 15)
                    return 50;

                if (c <= 40)
                    return 30;

                return 0;
            }


            if (c < 25)
                return 50;

            if (c <= 50)
                return 30;

            return 0;
        }


        // ============================================================
        // ENXOFRE
        // kg/ha de S
        //
        // a = Argila
        // b = interpretação do enxofre
        // ============================================================

        public double Enxofre(
            double? argila,
            string? interpretacao)
        {
            // --------------------------------------------------------
            // VALIDAÇÃO DA ARGILA
            // --------------------------------------------------------
            argila = argila / 10;
             
            if (!argila.HasValue)
            {
                throw new Exception(
                    "O valor de argila da análise não foi informado.");
            }


            // ========================================================
            // BAIXO
            // ========================================================

            if (interpretacao == "Baixo")
            {
                return argila.Value * 1.5;
            }


            // ========================================================
            // MÉDIO
            // ========================================================

            if (interpretacao == "Medio")
            {
                return argila.Value * 0.75;
            }


            // ========================================================
            // ADEQUADO / ALTO
            // ========================================================

            return 0;
        }
    }
}