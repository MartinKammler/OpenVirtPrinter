<#
.SYNOPSIS
    Removes the OpenVirtPrinter virtual printer. Run by the uninstaller.

.DESCRIPTION
    Leaving the queue behind after uninstalling would mean print jobs vanishing
    into a printer with nothing behind it, so uninstalling takes it away again.
    Needs administrator rights, which the uninstaller has.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = "SilentlyContinue"

# This product's queue, under its current name or the ones from before it was
# OpenVirtPrinter (Open-LeanPrint, LeanPrint) - not every printer that happens
# to contain a word.
Get-Printer | Where-Object { $_.Name -like "OpenVirtPrinter*" -or $_.Name -like "Open-LeanPrint*" -or
                             $_.Name -like "OpenLeanPrint*" -or $_.Name -like "LeanPrint*" } | ForEach-Object {
    Write-Host "Removing printer: $($_.Name)"
    Remove-Printer -Name $_.Name
}
exit 0
