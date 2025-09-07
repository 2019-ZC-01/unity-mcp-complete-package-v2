import * as z from 'zod';
import { Logger } from '../utils/logger.js';
import { McpUnity } from '../unity/mcpUnity.js';
import { McpServer } from '@modelcontextprotocol/sdk/server/mcp.js';

// Define console command parameter schema
const consoleCommandParamsSchema = z.object({
    // Required command parameter
    command: z.string(),
    // Optional command parameters (message, values, etc.)
    parameters: z.string().optional(),
    // Whether to capture and return output
    captureOutput: z.boolean().optional().default(false),
});

export function registerConsoleCommandTool(server: McpServer, mcpUnity: McpUnity, logger: Logger) {
    const toolName = 'console_command';  // Must match C# Name exactly
    const toolDescription = 'Execute Unity console commands and debug operations - advanced debugging, performance monitoring, system diagnostics';
    
    logger.info(`Registering tool: ${toolName}`);
    
    server.tool(toolName, toolDescription, consoleCommandParamsSchema.shape, async (params: any) => {
        try {
            logger.info(`Validating ${toolName} parameters:`, JSON.stringify(params, null, 2));
            
            const validatedParams = consoleCommandParamsSchema.parse(params);
            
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
