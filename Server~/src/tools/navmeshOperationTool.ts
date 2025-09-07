import * as z from 'zod';
import { Logger } from '../utils/logger.js';
import { McpUnity } from '../unity/mcpUnity.js';
import { McpServer } from '@modelcontextprotocol/sdk/server/mcp.js';

// Define agent settings schema
const AgentSettingsSchema = z.object({
    agentRadius: z.number().min(0.1).max(5.0).optional(),
    agentHeight: z.number().min(0.1).max(10.0).optional(),
    maxSlope: z.number().min(0).max(90).optional(),
    stepHeight: z.number().min(0.1).max(2.0).optional(),
    speed: z.number().min(0.1).max(20.0).optional(),
    stoppingDistance: z.number().min(0).max(10.0).optional()
}).optional();

// Define navmesh_operation parameter schema
const navmeshOperationParamsSchema = z.object({
    action: z.enum(['bake', 'update', 'clear', 'analyze']),
    areaType: z.enum(['walkable', 'obstacles', 'not_walkable']).optional(),
    agentSettings: AgentSettingsSchema
});

export function registerNavMeshOperationTool(server: McpServer, mcpUnity: McpUnity, logger: Logger) {
    const toolName = 'navmesh_operation';
    const toolDescription = 'Generate and update NavMesh for AI pathfinding on Mars terrain - enables astronaut navigation on 2km x 2km Mars colonization terrain';
    
    logger.info(`Registering tool: ${toolName}`);
    
    server.tool(toolName, toolDescription, navmeshOperationParamsSchema.shape, async (params: any) => {
        try {
            logger.info(`Validating ${toolName} parameters:`, JSON.stringify(params, null, 2));
            
            const validatedParams = navmeshOperationParamsSchema.parse(params);
            
            logger.info(`${toolName} validation passed, executing via Unity bridge...`);
            
            const response = await mcpUnity.sendRequest({
                method: toolName,
                params: validatedParams,
                timeout: 45000  // NavMesh operations can take longer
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