import * as z from 'zod';
import { Logger } from '../utils/logger.js';
import { McpUnity } from '../unity/mcpUnity.js';
import { McpServer } from '@modelcontextprotocol/sdk/server/mcp.js';

// Define parameter schema for get_assets tool
const getAssetsParamsSchema = z.object({
    path: z.string().optional().describe("Absolute location path to search within"),
    assetType: z.string().optional().describe("Unity asset type filter (e.g., MonoScript, GameObject, Material)"),
    searchPattern: z.string().optional().describe("Search pattern for asset names"),
    mode: z.enum(['all', 'metadata', 'name_only']).optional().default('all').describe("Data return mode"),
    limit: z.number().int().min(1).max(1000).optional().default(100).describe("Maximum number of assets to return"),
    recursive: z.boolean().optional().default(true).describe("Search subdirectories recursively"),
    creation_date_time: z.boolean().optional().default(false).describe("Include creation date/time"),
    size: z.boolean().optional().default(false).describe("Include file size information")
});

export function registerGetAssetsTool(server: McpServer, mcpUnity: McpUnity, logger: Logger) {
    const toolName = 'get_assets';
    const toolDescription = 'Asset search and metadata retrieval - query objects and return all available data with filtering options';
    
    logger.info(`Registering tool: ${toolName}`);
    
    server.tool(toolName, toolDescription, getAssetsParamsSchema.shape, async (params: any) => {
        try {
            logger.info(`Validating ${toolName} parameters:`, JSON.stringify(params, null, 2));
            
            const validatedParams = getAssetsParamsSchema.parse(params);
            
            logger.info(`${toolName} validation passed, executing via Unity bridge...`);
            
            const response = await mcpUnity.sendRequest({
                method: toolName,
                params: validatedParams,
                timeout: 120000
            });
            
            logger.info(`${toolName} completed successfully`);
            
            return {
                content: [{
                    type: 'text',
                    text: JSON.stringify(response, null, 2)
                }]
            };
        } catch (error) {
            logger.error(`Tool FAILED: ${toolName}`, {
                error: error,
                params: params
            });
            
            if (error instanceof z.ZodError) {
                return {
                    content: [{
                        type: 'text',
                        text: `Schema validation failed: ${JSON.stringify(error.errors, null, 2)}`
                    }],
                    isError: true
                };
            }
            
            return {
                content: [{
                    type: 'text',
                    text: `Error executing ${toolName}: ${error instanceof Error ? error.message : String(error)}`
                }],
                isError: true
            };
        }
    });
    
    logger.info(`Successfully registered tool: ${toolName}`);
}