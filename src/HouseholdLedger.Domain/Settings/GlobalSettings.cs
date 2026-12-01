// <copyright file="GlobalSettings.cs" company="HouseholdLedger">
// Copyright (c) HouseholdLedger. All rights reserved.
// </copyright>

namespace HouseholdLedger.Domain.Settings;

/// <summary>Stores application-wide settings with one stable identity.</summary>
public sealed class GlobalSettings
{
    /// <summary>The stable singleton row identifier.</summary>
    public const int SingletonId = 1;

    /// <summary>Initializes a new instance of the <see cref="GlobalSettings"/> class.</summary>
    /// <param name="displayCurrency">The supported display currency.</param>
    /// <param name="theme">The supported workbench theme.</param>
    /// <param name="currencyConfirmed">Whether the owner confirmed the household currency.</param>
    public GlobalSettings(
        DisplayCurrency displayCurrency,
        WorkbenchTheme theme = WorkbenchTheme.WorkbenchDark,
        bool currencyConfirmed = false)
    {
        EnsureSupported(displayCurrency);
        EnsureSupported(theme);
        if (currencyConfirmed && displayCurrency == DisplayCurrency.XXX)
        {
            throw new ArgumentOutOfRangeException(
                nameof(displayCurrency),
                "A confirmed household currency must be a named currency.");
        }

        this.Id = SingletonId;
        this.DisplayCurrency = displayCurrency;
        this.Theme = theme;
        this.CurrencyConfirmed = currencyConfirmed;
    }

    /// <summary>Gets the stable singleton row identifier.</summary>
    public int Id { get; private set; }

    /// <summary>Gets the global display currency.</summary>
    public DisplayCurrency DisplayCurrency { get; private set; }

    /// <summary>Gets a value indicating whether the owner confirmed the ledger currency.</summary>
    public bool CurrencyConfirmed { get; private set; }

    /// <summary>Gets the global workbench theme.</summary>
    public WorkbenchTheme Theme { get; private set; }

    /// <summary>Confirms the selected household currency once.</summary>
    /// <param name="displayCurrency">The supported named currency.</param>
    public void ConfirmCurrency(DisplayCurrency displayCurrency)
    {
        EnsureSupported(displayCurrency);
        if (displayCurrency == DisplayCurrency.XXX)
        {
            throw new ArgumentOutOfRangeException(
                nameof(displayCurrency),
                "A confirmed household currency must be a named currency.");
        }

        if (this.CurrencyConfirmed)
        {
            throw new InvalidOperationException("The household currency has already been confirmed.");
        }

        this.DisplayCurrency = displayCurrency;
        this.CurrencyConfirmed = true;
    }

    /// <summary>Changes the global workbench theme.</summary>
    /// <param name="theme">The supported workbench theme.</param>
    public void ChangeTheme(WorkbenchTheme theme)
    {
        EnsureSupported(theme);
        this.Theme = theme;
    }

    private static void EnsureSupported(DisplayCurrency displayCurrency)
    {
        if (!Enum.IsDefined(displayCurrency))
        {
            throw new ArgumentOutOfRangeException(
                nameof(displayCurrency),
                "The display currency is not supported.");
        }
    }

    private static void EnsureSupported(WorkbenchTheme theme)
    {
        if (!Enum.IsDefined(theme))
        {
            throw new ArgumentOutOfRangeException(nameof(theme), "The workbench theme is not supported.");
        }
    }
}
