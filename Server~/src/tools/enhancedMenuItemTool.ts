import * as z from 'zod';
import { Logger } from '../utils/logger.js';
import { McpUnity } from '../unity/mcpUnity.js';
import { McpServer } from '@modelcontextprotocol/sdk/server/mcp.js';

// Define your parameter schema
const enhancedMenuItemParamsSchema = z.object({
    // Define required parameters
    menuPath: z.string(),
    // Define optional parameters
    parameters: z.string().optional(),
    waitForCompletion: z.boolean().optional(),
    timeout: z.number().optional(),
});

export function registerEnhancedMenuItemTool(server: McpServer, mcpUnity: McpUnity, logger: Logger) {
    const toolName = 'enhanced_menu_item';  // Must match C# Name exactly
    const toolDescription = 'Enhanced Unity menu item execution with parameters, async control, and completion callbacks';
    
    logger.info(`Registering tool: ${toolName}`);
    
    server.tool(toolName, toolDescription, enhancedMenuItemParamsSchema.shape, async (params: any) => {
        try {
            logger.info(`Validating ${toolName} parameters:`, JSON.stringify(params, null, 2));
            
            const validatedParams = enhancedMenuItemParamsSchema.parse(params);
            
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
