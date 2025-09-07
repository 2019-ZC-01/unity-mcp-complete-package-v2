import * as z from 'zod';
import { Logger } from '../utils/logger.js';
import { McpUnity } from '../unity/mcpUnity.js';
import { McpServer } from '@modelcontextprotocol/sdk/server/mcp.js';

// Define parameter schema for create_file tool
const createFileParamsSchema = z.object({
    // Required parameters
    path: z.string().min(1, "Path cannot be empty"),
    content: z.string(), // Content can be empty string
    
    // Optional parameters
    name: z.string().optional(),
    encoding: z.string().optional().default("UTF-8"),
    overwrite: z.boolean().optional().default(true)
});

export function registerCreateFileTool(server: McpServer, mcpUnity: McpUnity, logger: Logger) {
    const toolName = 'create_file';
    const toolDescription = 'Create files in Unity system without file size limitation for direct script creation and large content generation';
    
    logger.info(`Registering tool: ${toolName}`);
    
    server.tool(toolName, toolDescription, createFileParamsSchema.shape, async (params: any) => {
        try {
            logger.info(`Validating ${toolName} parameters:`, JSON.stringify(params, null, 2));
            
            const validatedParams = createFileParamsSchema.parse(params);
            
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
