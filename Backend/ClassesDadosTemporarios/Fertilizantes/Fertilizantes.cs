public class Fertilizante
{
    public int id { get; set; }

    public string produto { get; set; } = "";

    public double preco_kg { get; set; }

    public double Nitrogenio { get; set; }

    public double Fósforo { get; set; }

    public double Potássio { get; set; }

    public double Exofre { get; set; }

    public bool DoUsuario { get; internal set; }

    public bool PrecoPersonalizado { get; set; }
}

