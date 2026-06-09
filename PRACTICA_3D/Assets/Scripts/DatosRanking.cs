using System;
using System.Collections.Generic;

// Estructura para cada fila del ranking
[Serializable]
public class EntradaRanking
{
    public string nombre;       // Nombre introducido por el jugador
    public int puntosEquipoA;   // Marcador equipo A (jugador)
    public int puntosEquipoB;   // Marcador equipo B (IA)
    public string resultado;    // "VICTORIA" o "DERROTA"
    public string fecha;        // dd/MM/yyyy HH:mm
}

// Clase contenedora para serialización JSON
[Serializable]
public class DatosRankings
{
    public List<EntradaRanking> listaRankings = new List<EntradaRanking>();
}
