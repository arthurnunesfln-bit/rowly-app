using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controla a barra de progresso "Reme mais..." exibindo metas diárias ou semanais.
/// </summary>
public class AthleteProgressBar : MonoBehaviour
{
    [SerializeField] private Image fillImage;
    [SerializeField] private TMP_Text progressLabel;
    [SerializeField] private TMP_Text remainingLabel;
    [SerializeField] private TMP_Text descriptionLabel;
    
    [SerializeField] private string dailyDescription = "REME MAIS {0}M PARA BATER SEU RECORDE DIÁRIO!";
    [SerializeField] private string weeklyDescription = "REME MAIS {0}M PARA BATER SEU RECORDE SEMANAL!";
    [SerializeField] private string firstDailyDescription = "COMPLETE SEU PRIMEIRO DIA DE TREINO PARA CRIAR UM NOVO RECORDE!";
    [SerializeField] private string firstWeeklyDescription = "COMPLETE SUA PRIMEIRA SEMANA DE TREINO PARA CRIAR UM NOVO RECORDE!";
    [SerializeField] private string firstProgressText = "~";
    [SerializeField] private string firstRemainingText = "";
    [SerializeField] private string surpassedDailyDescription = "PARABÉNS! VOCÊ SUPEROU SEU RECORDE DIÁRIO.";
    [SerializeField] private string surpassedWeeklyDescription = "PARABÉNS! VOCÊ SUPEROU SEU RECORDE SEMANAL.";
    [SerializeField] private string surpassedRemainingText = "RECORDE BATIDO!";
    
    public void SetProgress(ProgressContext context)
    {
        int clampedCurrent = Mathf.Max(0, context.CurrentMeters);
        int clampedTarget = Mathf.Max(1, context.TargetMeters);
        int clampedRemaining = Mathf.Max(0, context.RemainingMeters);
        
        if (fillImage != null)
        {
            if (context.HasRecord)
            {
                fillImage.fillAmount = context.HasSurpassedRecord
                    ? 1f
                    : Mathf.Clamp01((float)clampedCurrent / clampedTarget);
            }
            else
            {
                fillImage.fillAmount = 0f;
            }
        }
        
        if (progressLabel != null)
        {
            if (context.HasRecord)
            {
                if (context.HasSurpassedRecord && context.RecordMeters > 0)
                    progressLabel.SetText($"{clampedCurrent}/{context.RecordMeters}M");
                else
                    progressLabel.SetText($"{clampedCurrent}/{clampedTarget}M");
            }
            else
            {
                progressLabel.SetText(firstProgressText);
            }
        }
        
        if (remainingLabel != null)
        {
            if (context.HasRecord)
            {
                if (context.HasSurpassedRecord)
                    remainingLabel.SetText(surpassedRemainingText);
                else
                    remainingLabel.SetText(clampedRemaining > 0 ? $"{clampedRemaining}M" : surpassedRemainingText);
            }
            else
            {
                remainingLabel.SetText(firstRemainingText);
            }
        }
        
        if (descriptionLabel != null)
        {
        if (descriptionLabel != null)
        {
            if (context.HasRecord)
            {
                if (context.HasSurpassedRecord)
                {
                    descriptionLabel.SetText(context.IsWeekly ? surpassedWeeklyDescription : surpassedDailyDescription);
                }
                else
                {
                    var template = context.IsWeekly ? weeklyDescription : dailyDescription;
                    descriptionLabel.SetText(string.Format(template, clampedRemaining));
                }
            }
            else
            {
                descriptionLabel.SetText(context.IsWeekly ? firstWeeklyDescription : firstDailyDescription);
            }
        }
        }
    }
    
    [Serializable]
    public struct ProgressContext
    {
        public bool IsWeekly;
        public bool HasRecord;
        public bool HasSurpassedRecord;
        public int CurrentMeters;
        public int TargetMeters;
        public int RemainingMeters;
        public int RecordMeters;
        
        public static ProgressContext Daily(int currentMeters, int targetMeters, int remaining, int recordMeters, bool surpassed)
        {
            return new ProgressContext
            {
                IsWeekly = false,
                HasRecord = true,
                HasSurpassedRecord = surpassed,
                CurrentMeters = Mathf.Max(0, currentMeters),
                TargetMeters = Mathf.Max(1, Mathf.Max(targetMeters, currentMeters)),
                RemainingMeters = Mathf.Max(0, remaining),
                RecordMeters = Mathf.Max(0, recordMeters)
            };
        }
        
        public static ProgressContext DailyNoRecord()
        {
            return new ProgressContext
            {
                IsWeekly = false,
                HasRecord = false,
                CurrentMeters = 0,
                TargetMeters = 1,
                RemainingMeters = 0
            };
        }
        
        public static ProgressContext Weekly(int currentMeters, int targetMeters, int remaining, int recordMeters, bool surpassed)
        {
            return new ProgressContext
            {
                IsWeekly = true,
                HasRecord = true,
                HasSurpassedRecord = surpassed,
                CurrentMeters = Mathf.Max(0, currentMeters),
                TargetMeters = Mathf.Max(1, Mathf.Max(targetMeters, currentMeters)),
                RemainingMeters = Mathf.Max(0, remaining),
                RecordMeters = Mathf.Max(0, recordMeters)
            };
        }
        
        public static ProgressContext WeeklyNoRecord()
        {
            return new ProgressContext
            {
                IsWeekly = true,
                HasRecord = false,
                CurrentMeters = 0,
                TargetMeters = 1,
                RemainingMeters = 0
            };
        }
    }
}


