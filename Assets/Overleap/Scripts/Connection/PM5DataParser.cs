using UnityEngine;

public struct GeneralStatusData
{
    public float ElapsedTimeSeconds;
    public float DistanceMeters;
}

public struct AdditionalStatus1Data
{
    public float SpeedMetersPerSecond;
    public int StrokeRateSPM;
    public int HeartrateBPM;
    public float CurrentPaceSecondsPer500m;
    public float AveragePaceSecondsPer500m;
}

public struct AdditionalStatus2Data
{
    public int AveragePowerWatts;
    public int TotalCalories;
}

public class PM5DataParser
{
    // Manipulação e Parsing dos Dados Recebidos da Característica de Status Geral (0x0031)
    public GeneralStatusData ParseGeneralStatusData(byte[] data)
    {
        GeneralStatusData parsedData = new GeneralStatusData();

        // Característica 0x0031: C2 rowing general status characteristic (19 bytes)
        // Conteúdo: Elapsed Time (3 bytes), Distance (3 bytes), Workout Type (1 byte), etc.
        if (data.Length >= 6) // Mínimo para Tempo Decorrido e Distância
        {
            // Tempo Decorrido (Elapsed Time): 3 bytes (0.01 sec lsb) - Bytes 0, 1, 2
            // Formato: Lo, Mid, High
            int elapsedTimeRaw = (data[0] | (data[1] << 8) | (data[2] << 16));
            parsedData.ElapsedTimeSeconds = elapsedTimeRaw * 0.01f; // Converte para segundos

            // Distância (Distance): 3 bytes (0.1 m lsb) - Bytes 3, 4, 5
            // Formato: Lo, Mid, High
            int distanceRaw = (data[3] | (data[4] << 8) | (data[5] << 16));
            parsedData.DistanceMeters = distanceRaw * 0.1f; // Converte para metros
        }
        else
        {
            Debug.LogWarning($"Dados insuficientes para General Status. Tamanho: {data.Length}");
        }
        return parsedData;
    }

    // Manipulação e Parsing dos Dados Recebidos da Característica de Status Adicional 1 (0x0032)
    public AdditionalStatus1Data ParseAdditionalStatus1Data(byte[] data)
    {
        AdditionalStatus1Data parsedData = new AdditionalStatus1Data();

        // Característica 0x0032: C2 rowing additional status 1 characteristic (17 bytes)
        // Conteúdo: Elapsed Time (3 bytes), Speed (2 bytes), Stroke Rate (1 byte), Heartrate (1 byte),
        // Current Pace (2 bytes), Average Pace (2 bytes), Rest Distance (2 bytes), Rest Time (3 bytes), Erg Machine Type (1 byte)
        if (data.Length >= 11) // Mínimo para Stroke Rate, Heartrate, Current Pace, Average Pace
        {
            // Velocidade (Speed): 2 bytes (0.001 m/s lsb) - Bytes 3, 4
            // Formato: Lo, Hi
            int speedRaw = (data[3] | (data[4] << 8));
            parsedData.SpeedMetersPerSecond = speedRaw * 0.001f; // Converte para m/s

            // Taxa de Remada (Stroke Rate): 1 byte (strokes/min) - Byte 5
            parsedData.StrokeRateSPM = data[5];

            // Batimentos Cardíacos (Heartrate): 1 byte (bpm, 255=inválido) - Byte 6
            parsedData.HeartrateBPM = data[6];

            // Pace Atual (Current Pace): 2 bytes (0.01 sec lsb) - Bytes 7, 8
            // Formato: Lo, Hi
            int currentPaceRaw = (data[7] | (data[8] << 8));
            parsedData.CurrentPaceSecondsPer500m = currentPaceRaw * 0.01f; // Converte para segundos

            // Pace Médio (Average Pace): 2 bytes (0.01 sec lsb) - Bytes 9, 10
            // Formato: Lo, Hi
            int averagePaceRaw = (data[9] | (data[10] << 8));
            parsedData.AveragePaceSecondsPer500m = averagePaceRaw * 0.01f; // Converte para segundos
        }
        else
        {
            Debug.LogWarning($"Dados insuficientes para Additional Status 1. Tamanho: {data.Length}");
        }
        return parsedData;
    }

    // Manipulação e Parsing dos Dados Recebidos da Característica de Status Adicional 2 (0x0033)
    public AdditionalStatus2Data ParseAdditionalStatus2Data(byte[] data)
    {
        AdditionalStatus2Data parsedData = new AdditionalStatus2Data();

        // Característica 0x0033: C2 rowing additional status 2 characteristic (20 bytes)
        // Conteúdo: Elapsed Time (3 bytes), Interval Count (1 byte), Average Power (2 bytes),
        // Total Calories (2 bytes), Split/Int Avg Pace (2 bytes), Split/Int Avg Power (2 bytes), etc.
        if (data.Length >= 9) // Mínimo para Average Power e Total Calories
        {
            // Potência Média (Average Power): 2 bytes (watts) - Bytes 5, 6
            // Formato: Lo, Hi
            int averagePowerRaw = (data[5] | (data[6] << 8));
            parsedData.AveragePowerWatts = averagePowerRaw;

            // Calorias Totais (Total Calories): 2 bytes (cals) - Bytes 7, 8
            // Formato: Lo, Hi
            int totalCaloriesRaw = (data[7] | (data[8] << 8));
            parsedData.TotalCalories = totalCaloriesRaw;
        }
        else
        {
            Debug.LogWarning($"Dados insuficientes para Additional Status 2. Tamanho: {data.Length}");
        }
        return parsedData;
    }
}
