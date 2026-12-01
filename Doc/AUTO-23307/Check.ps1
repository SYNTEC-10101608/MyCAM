# AUTO-23307 issue-only checks: the automated parts of TEST-4 and TEST-11 in Plan.md.
# Long-lived checks (links, reference direction) are in Tools\GuidelineCheck.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File Doc\AUTO-23307\Check.ps1
# Exit code: the number of failed TESTs.

[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$Root = ( git -C $PSScriptRoot rev-parse --show-toplevel ).Trim()
Set-Location $Root
$nFailCount = 0

function Write-Result( [string]$Id, $FailList, [string[]]$Notes = @() )
{
	if( $FailList.Count -eq 0 ) {
		Write-Output "[$Id] PASS"
	}
	else {
		Write-Output "[$Id] FAIL ($( $FailList.Count ))"
		foreach( $szFail in $FailList ) {
			Write-Output "  $szFail"
		}
		$script:nFailCount++
	}
	foreach( $szNote in $Notes ) {
		Write-Output "  note: $szNote"
	}
}

function Get-Files( [string]$RelDir )
{
	if( -not ( Test-Path -LiteralPath $RelDir ) ) {
		return @()
	}
	return @( Get-ChildItem -LiteralPath $RelDir -Recurse -File -Force | ForEach-Object {
		$_.FullName.Substring( $Root.Length + 1 ).Replace( '\', '/' )
	} )
}

# ============================================================
# TEST-4 folders and removal of old paths
# ============================================================

$failList = New-Object System.Collections.Generic.List[string]
$noteList = New-Object System.Collections.Generic.List[string]

# target layout (Spec 2.1)
$expectArray = @(
	'.github/copilot-instructions.md'
	'.github/coding/general.md'
	'.github/coding/csharp.md'
	'.github/coding/cpp.md'
	'.github/coding/ui-style.md'
	'.github/coding/rules-by-file.md'
	'.github/coding/testing.md'
	'.github/docs/issue.md'
	'.github/docs/guideline.md'
	'.github/workflow/issue.md'
	'.github/workflow/review.md'
	'.github/workflow/git.md'
	'.github/setup/install.md'
	'.github/setup/build.md'
	'.github/setup/workspace.md'
	'.github/setup/deploy.md'
	'.github/tools/vs-copilot.md'
	'.github/tools/copilot-cli.md'
	'.github/tools/claude-code.md'
	'.claude/skills/issue/SKILL.md'
	'.claude/skills/review/SKILL.md'
	'.claude/skills/review/delegate.md'
	'.claude/skills/review/request-template.md'
	'.claude/skills/review/Invoke-CopilotReview.ps1'
	'.claude/skills/release-note/SKILL.md'
	'.claude/skills/handoff/SKILL.md'
	'Tools/GuidelineCheck/GuidelineCheck.bat'
	'Tools/GuidelineCheck/GuidelineCheck.ps1'
	'Tools/GuidelineCheck/README.md'
)
$actualArray = @( Get-Files '.github' ) + @( Get-Files '.claude/skills' ) + @( Get-Files 'Tools/GuidelineCheck' )
foreach( $szFile in $expectArray ) {
	if( $actualArray -cnotcontains $szFile ) {
		$failList.Add( "missing: $szFile" )
	}
}
foreach( $szFile in $actualArray ) {
	if( $expectArray -cnotcontains $szFile ) {
		$failList.Add( "not in Spec 2.1: $szFile" )
	}
}
foreach( $szFile in @( 'CLAUDE.md', 'Tools/UICheck/README.md' ) ) {
	if( -not ( Test-Path -LiteralPath $szFile ) ) {
		$failList.Add( "missing: $szFile" )
	}
}

# path rules are not used (DEC-40); an empty folder or a leftover probe also fails
if( Test-Path -LiteralPath '.claude/rules' ) {
	$failList.Add( ".claude/rules/ exists: $( ( Get-Files '.claude/rules' ) -join ', ' )" )
}

# old paths and names may stay only in issue documents under Doc/ (DEC-25)
$oldNameArray = @(
	'.github/team/', '.github/project/', '.github/instructions/', '.github/scripts/'
	'tool-uicheck.md', 'issue-start', 'ai-tools-review', 'SESSION.md'
	'team-overview', 'project-overview'
	'coding-general.md', 'coding-csharp.md', 'coding-cpp.md', 'coding-ui-style.md', 'coding-icon-design.md'
	'coding-architecture.md', 'process-docs.md', 'process-issue.md', 'process-review.md', 'process-git.md'
	'process-ai-review.md', 'env-build.md', 'env-worktree.md', 'env-ai-tools.md', 'tool-copilot-cli.md'
	'tool-claude-code.md'
)
$grepArgs = @( 'grep', '-n', '-I', '-F', '--untracked' )
foreach( $szName in $oldNameArray ) {
	$grepArgs += @( '-e', $szName )
}
$grepArgs += @( '--', '.', ':(exclude)Doc/' )
$hitArray = @( & git @grepArgs )
foreach( $szHit in $hitArray ) {
	$failList.Add( "old path: $szHit" )
}

# one-to-one moves keep their history
$moveMap = [ordered]@{
	'.github/workflow/git.md'      = '.github/team/process-git.md'
	'.github/coding/csharp.md'     = '.github/team/coding-csharp.md'
	'.github/tools/copilot-cli.md' = '.github/team/tool-copilot-cli.md'
}
foreach( $szNew in $moveMap.Keys ) {
	if( -not ( Test-Path -LiteralPath $szNew ) ) {
		continue
	}
	$pathArray = @( git log --follow --name-only --format= -- $szNew | Where-Object { $_ -ne '' } )
	if( $pathArray -cnotcontains $moveMap[ $szNew ] ) {
		$failList.Add( "history not followed: $szNew does not reach $( $moveMap[ $szNew ] )" )
	}
}
Write-Result 'TEST-4' $failList $noteList

# ============================================================
# TEST-11 .gitignore no longer excludes SESSION.md
# ============================================================

$failList = New-Object System.Collections.Generic.List[string]
$lineArray = [System.IO.File]::ReadAllLines( ( Join-Path $Root '.gitignore' ), [System.Text.Encoding]::UTF8 )
for( $i = 0; $i -lt $lineArray.Count; $i++ ) {
	if( $lineArray[ $i ] -match 'SESSION\.md' ) {
		$failList.Add( ".gitignore:$( $i + 1 )  $( $lineArray[ $i ] )" )
	}
}
Write-Result 'TEST-11' $failList @( 'the release note and MR description are checked by AI' )

exit $nFailCount
