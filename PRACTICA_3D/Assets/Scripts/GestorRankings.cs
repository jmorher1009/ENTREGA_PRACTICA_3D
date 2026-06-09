using System;
using System.IO;
using UnityEngine;

public class GestorRankings : MonoBehaviour
{
    // SINGLETON
    public static GestorRankings Instancia;
    // CONFIG
    private const int MAX_ENTRADAS = 3;

    private string RutaArchivo =>
        Path.Combine(Application.persistentDataPath, "rankings_volleyball.json"); 
    
    // DATOS
    private DatosRankings datos = new DatosRankings();

    // AWAKE
    private void Awake()
    {
        if (Instancia != null)
        {
            Destroy(gameObject);
            return;
        }

        Instancia = this;
        DontDestroyOnLoad(gameObject);
        CargarRanking();
    }

 
    // GUARDAR ENTRADA
    public void GuardarEntrada(string nombre, int puntosA, int puntosB)
    {
        EntradaRanking entrada = new EntradaRanking
        {
            nombre        = string.IsNullOrWhiteSpace(nombre) ? "Anónimo" : nombre,
            puntosEquipoA = puntosA,
            puntosEquipoB = puntosB,
            resultado     = puntosA > puntosB ? "VICTORIA" : "DERROTA",
            fecha         = DateTime.Now.ToString("dd/MM/yyyy HH:mm")
        };

        datos.listaRankings.Add(entrada);

        // Ordenar por diferencia de puntos (mayor diferencia primero)
        datos.listaRankings.Sort((a, b) =>
        {
            int difA = Math.Abs(a.puntosEquipoA - a.puntosEquipoB);
            int difB = Math.Abs(b.puntosEquipoA - b.puntosEquipoB);
            return difB.CompareTo(difA);
        });

        // Limitar a MAX_ENTRADAS
        if (datos.listaRankings.Count > MAX_ENTRADAS)
            datos.listaRankings.RemoveAt(datos.listaRankings.Count - 1);

        GuardarJSON();

        Debug.Log($"[Ranking] Entrada guardada: {entrada.nombre} | {puntosA}-{puntosB} | {entrada.resultado}");
    }

 
    // TEXTO FORMATEADO PARA UI
    public string ObtenerTextoFormateado()
    {
        if (datos.listaRankings.Count == 0)
            return "No hay partidas registradas aún.";

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("<b>RANKINGS</b>");

        for (int i = 0; i < datos.listaRankings.Count; i++)
        {
            EntradaRanking e = datos.listaRankings[i];
            int diferencia = Math.Abs(e.puntosEquipoA - e.puntosEquipoB);

            sb.AppendLine($"{i + 1}.<b>{e.nombre}</b>");
            sb.AppendLine($"   Marcador: {e.puntosEquipoA} - {e.puntosEquipoB}  ({e.resultado})");
            sb.AppendLine($"   Diferencia: {diferencia} puntos");
            sb.AppendLine($"   {e.fecha}\n");
        }

        return sb.ToString();
    }


    // ACCESO A LISTA
    public DatosRankings ObtenerDatos()
    {
        return datos;
    }

    // I/O JSON
    private void GuardarJSON()
    {
        string json = JsonUtility.ToJson(datos, true);
        File.WriteAllText(RutaArchivo, json);
    }

    private void CargarRanking()
    {
        if (!File.Exists(RutaArchivo))
        {
            datos = new DatosRankings();
            return;
        }

        try
        {
            string json = File.ReadAllText(RutaArchivo);
            datos = JsonUtility.FromJson<DatosRankings>(json);

            if (datos == null)
                datos = new DatosRankings();

            Debug.Log($"[Ranking] Cargadas {datos.listaRankings.Count} entradas.");
        }
        catch (Exception ex)
        {
            Debug.LogError("[Ranking] Error al cargar: " + ex.Message);
            datos = new DatosRankings();
        }
    }
}
