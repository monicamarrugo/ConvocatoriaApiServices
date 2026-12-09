# Complemento del SQL: ejecutar en el equipo donde residen uploads.
# CSV exportado de SELECT DISTINCT raiz,ruta,compartido FROM cleanup_files.
[CmdletBinding()]
param(
 [Parameter(Mandatory)][string]$ManifestCsv,
 [Parameter(Mandatory)][string]$RootsJson,
 [switch]$Eliminar,
 [switch]$IncluirCompartidos
)
$ErrorActionPreference='Stop'
$roots=Get-Content -LiteralPath $RootsJson -Raw | ConvertFrom-Json
$plan=@()
foreach($row in (Import-Csv -LiteralPath $ManifestCsv)) {
 if($row.compartido -in @('true','t','True','1') -and !$IncluirCompartidos){throw 'El manifiesto contiene documentos compartidos. Revise antes de usar -IncluirCompartidos.'}
 $rootValue=$roots.PSObject.Properties[$row.raiz].Value
 if(!$rootValue -or ![IO.Path]::IsPathRooted($rootValue)){throw "Falta raíz absoluta para $($row.raiz)"}
 if([IO.Path]::IsPathRooted($row.ruta)){throw 'Ruta heredada absoluta: revisar manualmente; no se elimina.'}
 $root=[IO.Path]::GetFullPath($rootValue).TrimEnd('\','/')
 $path=[IO.Path]::GetFullPath((Join-Path $root $row.ruta))
 if(!$path.StartsWith($root+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw "Ruta fuera de la raíz permitida: $path"}
 # No seguir junctions ni enlaces simbólicos en ningún componente.
 $part=$path
 while($part){
  if(Test-Path -LiteralPath $part){
   if((Get-Item -LiteralPath $part -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw "Enlace no permitido: $part"}
  }
  $parent=[IO.Path]::GetDirectoryName($part)
  if($parent -eq $part){break};$part=$parent
 }
 if(Test-Path -LiteralPath $path -PathType Container){throw 'El manifiesto debe contener solo archivos, no carpetas.'}
 $plan += [pscustomobject]@{Ruta=$path;Existe=(Test-Path -LiteralPath $path -PathType Leaf)}
}
$plan=$plan | Sort-Object Ruta -Unique
$plan | Format-Table -AutoSize
if(!$Eliminar){Write-Host 'VISTA PREVIA: no se eliminó ningún archivo.';return}
foreach($item in $plan){if($item.Existe){Remove-Item -LiteralPath $item.Ruta -Force}}
Write-Host 'Archivos del manifiesto eliminados. Revisar aparte archivos históricos sin referencia, copias y respaldos.'
