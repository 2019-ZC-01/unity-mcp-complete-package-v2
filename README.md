# Unity MCP Complete Package v2.3 - LIVE RESTORATION BACKUP

⚠️ **WARNING: This is a RESTORATION BACKUP, not a Unity Package**

## Current Version Information
- **Package Version**: 1.2.0
- **Package Hash**: 0d1b088d96a5c0c61dce892dff729cd033d6e93d (Verified: 0d1b088d96a5)
- **Custom Tools**: 38 Mars colonization tools
- **Backup Date**: 2025-09-07 05:00:19 EST
- **Unity Version**: 6.0
- **Project**: The American Astronauts - Mars Colonization Game
- **Source Project**: TheAmericanAstronauts07
- **Git User**: 2019-ZC-01
- **Auto-Created**: true

## Purpose
- Complete backup of LIVE Unity MCP package + custom tools
- Preserves .meta files and GUIDs for proper restoration
- **Cannot be installed as a Unity package via git URL**
- **Automatic repository creation via GitHub API**

## Source Locations (Live Unity Project)
- **Base Package**: `Library/PackageCache/com.gamelovers.mcp-unity@0d1b088d96a5`
- **Custom Tools**: `Assets/Scripts/MCP/Tools/` (38 tools)
- **Unity Project**: `C:/3/08.17.2025.AA/TheAmericanAstronauts07`

## Restoration Process
1. Clone this repository: `git clone https://github.com/2019-ZC-01/unity-mcp-complete-package-v2.git`
2. Copy base package files to Unity project's appropriate location
3. Copy `Assets/Scripts/MCP/` to target project's `Assets/Scripts/MCP/`
4. Unity will recognize existing .meta files and preserve references

## DO NOT attempt to install via Unity Package Manager
This will fail due to .meta files being present. Use manual file copying only.

## Custom Tools Included
All 38 custom Mars colonization tools with:
- Enhanced Protocol v11.0 with failsafe mechanisms
- Unity 6.0 compatibility verified  
- Mars game integration with specialized diagnostics
- Complete rollback and verification systems

## Automation Setup
For automatic repository creation, set up GitHub Personal Access Token:
```bash
export GITHUB_TOKEN='your_token_here'
echo 'export GITHUB_TOKEN="your_token_here"' >> ~/.bashrc
```

## Version History
- **v2.3**: Automatic repository creation via GitHub API
- **v2.2**: Auto-detects git username, improved repository creation  
- **v2.1**: Corrected package hash from live verification (0d1b088d96a5)
- **v2.0**: Updated from TheAmericanAstronauts06 to TheAmericanAstronauts07

**Generated from LIVE Unity project state - Version 2.3**
