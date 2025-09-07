import * as z from 'zod';
import { Logger } from '../utils/logger.js';
import { McpUnity } from '../unity/mcpUnity.js';
import { McpServer } from '@modelcontextprotocol/sdk/server/mcp.js';

// Define parameter schema
const triggerAnimationParamsSchema = z.object({
    // Required: the GameObject with the Animator component
    animatorObject: z.string().min(1, "animatorObject cannot be empty"),
    
    // Optional: trigger name to activate
    triggerName: z.string().optional(),
    
    // Optional: state name to play directly
    stateName: z.string().optional(),
    
    // Optional: animator parameters to set
    parameters: z.record(z.union([
        z.number(),
        z.boolean(),
        z.string()
    ])).optional()
});

export function registerTriggerAnimationTool(server: McpServer, mcpUnity: McpUnity, logger: Logger) {
    const toolName = 'trigger_animation';  // Must match C# Name exactly
    const toolDescription = 'Control Unity Animator states and transitions for astronaut task execution';
    
    logger.info(`Registering tool: ${toolName}`);
    
    server.tool(toolName, toolDescription, triggerAnimationParamsSchema.shape, async (params: any) => {
        try {
            logger.info(`Validating ${toolName} parameters:`, JSON.stringify(params, null, 2));
            
            const validatedParams = triggerAnimationParamsSchema.parse(params);
            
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
