import * as z from 'zod';
import { Logger } from '../utils/logger.js';
import { McpUnity } from '../unity/mcpUnity.js';
import { McpServer } from '@modelcontextprotocol/sdk/server/mcp.js';

// Define parameter schema for poll_directory
const pollDirectoryParamsSchema = z.object({
    path: z.string().min(1, "Path is required"),
    mode: z.enum(['all', 'metadata', 'name_only']).optional().default('all'),
    assetType: z.string().optional(),
    searchPattern: z.string().optional(),
    recursive: z.boolean().optional().default(true),
    limit: z.number().int().min(1).max(1000).optional().default(100),
    creation_date_time: z.boolean().optional().default(false),
    size: z.boolean().optional().default(false)
});

export function registerPollDirectoryTool(server: McpServer, mcpUnity: McpUnity, logger: Logger) {
    const toolName = 'poll_directory';
    const toolDescription = 'Directory scanning with advanced filtering for Unity Asset Database - query objects and return all available data with filtering options';
    
    logger.info(`Registering tool: ${toolName}`);
    
    server.tool(toolName, toolDescription, pollDirectoryParamsSchema.shape, async (params: any) => {
        try {
            logger.info(`Validating ${toolName} parameters:`, JSON.stringify(params, null, 2));
            
            const validatedParams = pollDirectoryParamsSchema.parse(params);
            
            logger.info(`${toolName} validation passed, executing via Unity bridge...`);
            
            const response = await mcpUnity.sendRequest({
                method: toolName,
                params: validatedParams,
                timeout: 30000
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