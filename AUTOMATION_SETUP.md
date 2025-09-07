# GitHub Token Setup for Automation

## One-Time Setup Instructions

1. **Create Personal Access Token**:
   - Go to: https://github.com/settings/tokens
   - Click "Generate new token (classic)"
   - Name: "Unity MCP Backup Automation"
   - Scopes: Check "repo" (Full control of private repositories)
   - Click "Generate token"
   - **Copy the token immediately** (you won't see it again)

2. **Set Environment Variable**:
   ```bash
   # Temporary (current session only)
   export GITHUB_TOKEN='your_token_here'
   
   # Permanent (add to shell profile)
   echo 'export GITHUB_TOKEN="your_token_here"' >> ~/.bashrc
   source ~/.bashrc
   ```

3. **Verify Setup**:
   ```bash
   echo $GITHUB_TOKEN
   # Should display your token
   ```

4. **Run Backup Script**:
   ```bash
   ./09.06.2025.push-unity-mcp-live-backup-v2.3.sh
   # Will automatically create repository and push
   ```

## Security Notes
- Keep your token secure and private
- Token provides full access to your repositories
- You can revoke/regenerate tokens anytime at GitHub settings

## For Frequent Backups
Once setup is complete, simply run the script - it will:
- Auto-detect git username
- Create repository if it doesn't exist
- Push latest package state
- Create version tags automatically
