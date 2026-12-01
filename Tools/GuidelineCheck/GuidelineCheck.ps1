# Guideline checks: relative links, anchors and @ references are valid, and references only point downward.
# Usage (from any folder):
#   powershell -NoProfile -ExecutionPolicy Bypass -File Tools\GuidelineCheck\GuidelineCheck.ps1
#       [-Issue <folder>[,<folder>]] [-Root <repo>]
# Exit code: 0 when every check passes, 1 otherwise.

[CmdletBinding( PositionalBinding = $false )]
param(
	# issue folders relative to the root (e.g. Doc\AUTO-23307); their links are checked, their reference direction
	# is not
	[string[]]$Issue = @(),

	# repository root; defaults to the repository that holds this script
	[string]$Root = ''
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

# powershell -File passes "a,b" as one string
$Issue = @( $Issue | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' } )

if( $Root -eq '' ) {
	$Root = Join-Path $PSScriptRoot '..\..'
}
$Root = ( Resolve-Path -LiteralPath $Root ).Path.TrimEnd( '\' )

# ============================================================
# Files and layers
# ============================================================

function Get-RelPath( [string]$FullPath )
{
	return $FullPath.Substring( $Root.Length + 1 ).Replace( '\', '/' )
}

function Test-InRoot( [string]$FullPath )
{
	return $FullPath.StartsWith( $Root + '\', [System.StringComparison]::OrdinalIgnoreCase )
}

function Get-ScanFiles()
{
	$fileList = New-Object System.Collections.Generic.List[string]
	foreach( $szDir in @( '.github', '.claude\skills' ) ) {
		$szFull = Join-Path $Root $szDir
		if( Test-Path -LiteralPath $szFull ) {
			Get-ChildItem -LiteralPath $szFull -Recurse -File -Filter '*.md' |
				ForEach-Object { $fileList.Add( $_.FullName ) }
		}
	}

	$szClaude = Join-Path $Root 'CLAUDE.md'
	if( Test-Path -LiteralPath $szClaude ) {
		$fileList.Add( $szClaude )
	}

	$szTools = Join-Path $Root 'Tools'
	if( Test-Path -LiteralPath $szTools ) {
		Get-ChildItem -LiteralPath $szTools -Directory | ForEach-Object {
			$szReadme = Join-Path $_.FullName 'README.md'
			if( Test-Path -LiteralPath $szReadme ) {
				$fileList.Add( $szReadme )
			}
		}
	}

	foreach( $szIssue in $Issue ) {
		$szFull = Join-Path $Root $szIssue
		if( -not ( Test-Path -LiteralPath $szFull -PathType Container ) ) {
			throw "issue folder not found: $szIssue"
		}
		Get-ChildItem -LiteralPath $szFull -Recurse -File -Filter '*.md' |
			ForEach-Object { $fileList.Add( $_.FullName ) }
	}
	return @( $fileList | Sort-Object -Unique )
}

# 1 resident, 2 skill, 3 guideline, 4 environment and tools; 0 when the path belongs to no layer
function Get-Layer( [string]$RelPath )
{
	if( $RelPath -eq 'CLAUDE.md' -or $RelPath -eq '.github/copilot-instructions.md' ) {
		return 1
	}
	if( $RelPath.StartsWith( '.claude/skills/' ) ) {
		return 2
	}
	if( $RelPath -match '^\.github/(coding|docs|workflow)/' ) {
		return 3
	}
	if( $RelPath -match '^\.github/(setup|tools)/' -or $RelPath.StartsWith( 'Tools/' ) ) {
		return 4
	}
	return 0
}

$LayerName = @{ 1 = 'resident'; 2 = 'skill'; 3 = 'guideline'; 4 = 'environment/tools' }

# GitLab is case sensitive, so every segment below the root must match the real name exactly
function Test-PathExact( [string]$FullPath )
{
	if( -not ( Test-Path -LiteralPath $FullPath ) ) {
		return $false
	}
	if( -not ( Test-InRoot $FullPath ) ) {
		return $true
	}
	$szCurrent = $Root
	foreach( $szPart in ( Get-RelPath $FullPath ).Split( '/' ) ) {
		$nameArray = @( Get-ChildItem -LiteralPath $szCurrent -Force -Name )
		if( -not ( $nameArray -ccontains $szPart ) ) {
			return $false
		}
		$szCurrent = Join-Path $szCurrent $szPart
	}
	return $true
}

# ============================================================
# Markdown parsing
# ============================================================

# Returns the lines outside fenced code blocks: @{ No; Raw; Text }, Text without inline code.
function Get-ProseLines( [string]$FullPath )
{
	$lineArray = [System.IO.File]::ReadAllLines( $FullPath, [System.Text.Encoding]::UTF8 )
	$resultList = New-Object System.Collections.Generic.List[object]
	$szFence = ''
	for( $i = 0; $i -lt $lineArray.Count; $i++ ) {
		$szLine = $lineArray[ $i ]
		if( $szLine -match '^\s*(`{3,}|~{3,})' ) {
			$szMark = $Matches[ 1 ]
			if( $szFence -eq '' ) {
				$szFence = $szMark
				continue
			}

			# a closing fence uses the same character and is at least as long as the opening one
			if( $szMark[ 0 ] -eq $szFence[ 0 ] -and $szMark.Length -ge $szFence.Length ) {
				$szFence = ''
				continue
			}
		}
		if( $szFence -ne '' ) {
			continue
		}
		$szProse = [regex]::Replace( $szLine, '(`+)(.+?)\1', '' )
		$resultList.Add( [pscustomobject]@{ No = $i + 1; Raw = $szLine; Text = $szProse } )
	}
	return $resultList
}

# GitHub keeps letters, marks, digits, connector punctuation, spaces and hyphens, then turns spaces into hyphens;
# GitLab also collapses repeated hyphens. The files are read on both, so either form is accepted.
function Get-Slugs( [string]$Heading )
{
	$szText = $Heading -replace '!?\[([^\]]*)\]\([^)]*\)', '$1'
	$szText = $szText.Replace( '`', '' ).Replace( '*', '' ).ToLowerInvariant()
	$szText = [regex]::Replace( $szText, '[^\p{L}\p{M}\p{Nd}\p{Pc} -]', '' )
	$szGitHub = $szText.Replace( ' ', '-' )
	$szGitLab = [regex]::Replace( $szText.Trim(), '\s', '-' ) -replace '-{2,}', '-'
	return @( $szGitHub, $szGitLab ) | Select-Object -Unique
}

$AnchorCache = @{}

function Get-Anchors( [string]$FullPath )
{
	# the leading comma keeps the set as one object: PowerShell would unroll it into a string (one heading, so
	# Contains becomes a substring match) or $null (no heading)
	if( $AnchorCache.ContainsKey( $FullPath ) ) {
		return , $AnchorCache[ $FullPath ]
	}
	$anchorSet = New-Object 'System.Collections.Generic.HashSet[string]'
	$countMap = @{}
	foreach( $line in ( Get-ProseLines $FullPath ) ) {
		if( $line.Raw -notmatch '^\s{0,3}#{1,6}\s+(.*?)(\s+#+)?\s*$' ) {
			continue
		}
		foreach( $szSlug in ( Get-Slugs $Matches[ 1 ] ) ) {

			# repeated headings get -1, -2 ... in order
			if( $countMap.ContainsKey( $szSlug ) ) {
				$countMap[ $szSlug ]++
				[void]$anchorSet.Add( "$szSlug-$( $countMap[ $szSlug ] )" )
			}
			else {
				$countMap[ $szSlug ] = 0
				[void]$anchorSet.Add( $szSlug )
			}
		}
	}
	$AnchorCache[ $FullPath ] = $anchorSet
	return , $anchorSet
}

# Returns the references of a file: @{ Line; Target; Anchor; IsMention }.
# Target is relative to the file, empty for an anchor in the same file; for a mention it is the full path.
function Get-Links( [string]$FullPath )
{
	$linkList = New-Object System.Collections.Generic.List[object]
	$isClaude = ( Split-Path $FullPath -Leaf ) -ceq 'CLAUDE.md'
	foreach( $line in ( Get-ProseLines $FullPath ) ) {

		# a file path in inline code is a reference too, otherwise writing the name instead of a link would hide an
		# upward or cyclic dependency; only existing files count, folders and placeholders only describe the layout.
		# Paths from the repository root and paths relative to this file (./ or ../) are both resolved.
		foreach( $match in [regex]::Matches( $line.Raw, '`([^`\s<>*]+)`' ) ) {
			$szPath = $match.Groups[ 1 ].Value.Replace( '\', '/' )
			if( $szPath -cmatch '^(\.github/|\.claude/|Tools/|CLAUDE\.md$)' ) {
				$szMention = Join-Path $Root $szPath
			}
			elseif( $szPath.StartsWith( './' ) -or $szPath.StartsWith( '../' ) ) {
				$szMention = Join-Path ( Split-Path $FullPath ) $szPath
			}
			else {
				continue
			}

			# text such as "file.md:15" is not a path
			try {
				$szMention = [System.IO.Path]::GetFullPath( $szMention )
			}
			catch {
				continue
			}
			if( ( Test-Path -LiteralPath $szMention -PathType Leaf ) -and ( Test-PathExact $szMention ) ) {
				$linkList.Add( [pscustomobject]@{ Line = $line.No; Target = $szMention; Anchor = ''; IsMention = $true } )
			}
		}

		foreach( $match in [regex]::Matches( $line.Text, '!?\[[^\]]*\]\(\s*<?([^)\s>]+)>?(?:\s+"[^"]*")?\s*\)' ) ) {
			$szUrl = $match.Groups[ 1 ].Value

			# external links (http:, mailto: ...) are not checked
			if( $szUrl -match '^[a-zA-Z][a-zA-Z0-9+.-]*:' ) {
				continue
			}
			$szAnchor = ''
			$nHash = $szUrl.IndexOf( '#' )
			if( $nHash -ge 0 ) {
				$szAnchor = [Uri]::UnescapeDataString( $szUrl.Substring( $nHash + 1 ) )
				$szUrl = $szUrl.Substring( 0, $nHash )
			}
			$szTarget = [Uri]::UnescapeDataString( $szUrl )
			$linkList.Add( [pscustomobject]@{ Line = $line.No; Target = $szTarget; Anchor = $szAnchor; IsMention = $false } )
		}

		# Claude Code loads the "@path" lines of CLAUDE.md; paths under the home folder are personal and not checked
		if( $isClaude -and $line.Text -match '^\s*@([^~\s]\S*)\s*$' ) {
			$linkList.Add( [pscustomobject]@{ Line = $line.No; Target = $Matches[ 1 ]; Anchor = ''; IsMention = $false } )
		}
	}
	return $linkList
}

# ============================================================
# Same-layer cycles (Tarjan's strongly connected components)
# ============================================================

function Find-Cycles( [hashtable]$Graph )
{
	$script:nIndex = 0
	$script:indexMap = @{}
	$script:lowMap = @{}
	$script:stack = New-Object System.Collections.Generic.Stack[string]
	$script:onStack = @{}
	$script:sccList = New-Object System.Collections.Generic.List[object]

	function Visit( [string]$Node )
	{
		$script:indexMap[ $Node ] = $script:nIndex
		$script:lowMap[ $Node ] = $script:nIndex
		$script:nIndex++
		$script:stack.Push( $Node )
		$script:onStack[ $Node ] = $true
		foreach( $szNext in $Graph[ $Node ].Keys ) {
			if( -not $script:indexMap.ContainsKey( $szNext ) ) {
				Visit $szNext
				$script:lowMap[ $Node ] = [Math]::Min( $script:lowMap[ $Node ], $script:lowMap[ $szNext ] )
			}
			elseif( $script:onStack[ $szNext ] ) {
				$script:lowMap[ $Node ] = [Math]::Min( $script:lowMap[ $Node ], $script:indexMap[ $szNext ] )
			}
		}
		if( $script:lowMap[ $Node ] -eq $script:indexMap[ $Node ] ) {
			$memberList = New-Object System.Collections.Generic.List[string]
			do {
				$szTop = $script:stack.Pop()
				$script:onStack[ $szTop ] = $false
				$memberList.Add( $szTop )
			} while( $szTop -ne $Node )
			if( $memberList.Count -gt 1 ) {
				$script:sccList.Add( $memberList )
			}
		}
	}

	foreach( $szNode in @( $Graph.Keys | Sort-Object ) ) {
		if( -not $script:indexMap.ContainsKey( $szNode ) ) {
			Visit $szNode
		}
	}
	return $script:sccList
}

# ============================================================
# Checks
# ============================================================

$fileArray = Get-ScanFiles
$issueRootArray = @( $Issue | ForEach-Object {
	( Resolve-Path -LiteralPath ( Join-Path $Root $_ ) ).Path.TrimEnd( '\' ) + '\'
} )
$linkFailList = New-Object System.Collections.Generic.List[string]
$dirFailList = New-Object System.Collections.Generic.List[string]
$nLinkCount = 0

# per layer: source -> @{ target -> first line }
$graphMap = @{ 1 = @{}; 2 = @{}; 3 = @{}; 4 = @{} }

foreach( $szFile in $fileArray ) {
	$szRel = Get-RelPath $szFile
	$isIssue = @( $issueRootArray | Where-Object {
		$szFile.StartsWith( $_, [System.StringComparison]::OrdinalIgnoreCase )
	} ).Count -gt 0
	$nLayer = Get-Layer $szRel

	# every guideline file needs a layer, otherwise its references are never checked
	if( -not $isIssue -and $nLayer -eq 0 ) {
		$dirFailList.Add( "$szRel`: not in any layer (resident, skill, guideline, environment/tools)" )
	}
	if( $nLayer -gt 0 -and -not $graphMap[ $nLayer ].ContainsKey( $szRel ) ) {
		$graphMap[ $nLayer ][ $szRel ] = @{}
	}

	foreach( $link in ( Get-Links $szFile ) ) {
		$nLinkCount++
		$szWhere = "$szRel`:$( $link.Line )"
		if( $link.IsMention ) {
			$szTarget = $link.Target
		}
		elseif( $link.Target -eq '' ) {
			$szTarget = $szFile
		}
		else {
			$szJoined = Join-Path ( Split-Path $szFile ) $link.Target
			$szTarget = [System.IO.Path]::GetFullPath( $szJoined ).TrimEnd( '\' )
		}

		# link validity; a mention is only emitted for an existing file
		if( -not ( Test-PathExact $szTarget ) ) {
			$linkFailList.Add( "$szWhere  broken link: $( $link.Target )" )
			continue
		}
		$isAnchorChecked = ( $link.Anchor -ne '' -and $szTarget -match '\.md$' )
		if( $isAnchorChecked -and -not ( Get-Anchors $szTarget ).Contains( $link.Anchor ) ) {
			$linkFailList.Add( "$szWhere  broken anchor: $( $link.Target )#$( $link.Anchor )" )
		}

		# reference direction; issue documents and paths outside the layers are not checked
		if( $isIssue -or $nLayer -eq 0 -or $szTarget -eq $szFile -or -not ( Test-InRoot $szTarget ) ) {
			continue
		}
		$szTargetRel = Get-RelPath $szTarget
		$nTargetLayer = Get-Layer $szTargetRel
		if( $nTargetLayer -eq 0 ) {
			continue
		}

		# the resident files are always loaded, so naming them is not a dependency
		if( $link.IsMention -and $nTargetLayer -eq 1 ) {
			continue
		}
		$szKind = 'reference'
		if( $link.IsMention ) {
			$szKind = 'path mention'
		}
		if( $nTargetLayer -lt $nLayer ) {
			$szLayers = "$( $LayerName[ $nLayer ] ) -> $( $LayerName[ $nTargetLayer ] )"
			$dirFailList.Add( "$szWhere  upward $szKind`: $szLayers $szTargetRel" )
		}
		elseif( $nTargetLayer -eq $nLayer -and -not $graphMap[ $nLayer ][ $szRel ].ContainsKey( $szTargetRel ) ) {
			$graphMap[ $nLayer ][ $szRel ][ $szTargetRel ] = $link.Line
		}
	}
}

foreach( $nLayer in 1..4 ) {
	$graph = $graphMap[ $nLayer ]

	# targets that are not scanned files (e.g. a script) still need a node
	foreach( $szSource in @( $graph.Keys ) ) {
		foreach( $szTarget in @( $graph[ $szSource ].Keys ) ) {
			if( -not $graph.ContainsKey( $szTarget ) ) {
				$graph[ $szTarget ] = @{}
			}
		}
	}
	# @() keeps a single component as one item, otherwise foreach would walk its file names
	foreach( $memberList in @( Find-Cycles $graph ) ) {
		$edgeList = New-Object System.Collections.Generic.List[string]
		foreach( $szSource in ( $memberList | Sort-Object ) ) {
			foreach( $szTarget in ( $graph[ $szSource ].Keys | Sort-Object ) ) {
				if( $memberList.Contains( $szTarget ) ) {
					$edgeList.Add( "$szSource`:$( $graph[ $szSource ][ $szTarget ] ) -> $szTarget" )
				}
			}
		}
		$dirFailList.Add( "same-layer cycle ($( $LayerName[ $nLayer ] )): $( $edgeList -join ', ' )" )
	}
}

# ============================================================
# Report
# ============================================================

function Write-Check( [string]$Name, [string]$Summary, $FailList )
{
	if( $FailList.Count -eq 0 ) {
		Write-Output "[GuidelineCheck] $Name`: PASS ($Summary)"
		return
	}
	Write-Output "[GuidelineCheck] $Name`: FAIL ($( $FailList.Count ))"
	foreach( $szFail in $FailList ) {
		Write-Output "  $szFail"
	}
}

Write-Check 'links' "$( $fileArray.Count ) files, $nLinkCount references" $linkFailList
Write-Check 'direction' 'downward only, no same-layer cycle' $dirFailList
if( $linkFailList.Count + $dirFailList.Count -eq 0 ) {
	Write-Output '[GuidelineCheck] PASS'
	exit 0
}
Write-Output '[GuidelineCheck] FAIL'
exit 1
