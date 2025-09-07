import * as z from 'zod';
import { Logger } from '../utils/logger.js';
import { McpUnity } from '../unity/mcpUnity.js';
import { McpServer } from '@modelcontextprotocol/sdk/server/mcp.js';

// Define parameter schema
const sceneManagementParamsSchema = z.object({
    action: z.enum(['save', 'load', 'create_new', 'list', 'backup', 'restore']),
    scenePath: z.string().optional(),
    additiveLoad: z.boolean().optional().default(false)
});

export function registerSceneManagementTool(server: McpServer, mcpUnity: McpUnity, logger: Logger) {
    const toolName = 'scene_management';
    const toolDescription = 'Save, load, and manage Unity scene states - persist Level 1 progress, reload mission states, handle multi-scene management';
    
    logger.info(`Registering tool: ${toolName}`);
    
    server.tool(toolName, toolDescription, sceneManagementParamsSchema.shape, async (params: any) => {
        try {
            logger.info(`Validating ${toolName} parameters:`, JSON.stringify(params, null, 2));
            
            const validatedParams = sceneManagementParamsSchema.parse(params);
            
            // Additional validation for scenePath requirement
            if (validatedParams.action !== 'list' && !validatedParams.scenePath) {
                throw new Error('scenePath is required for this action');
            }
            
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