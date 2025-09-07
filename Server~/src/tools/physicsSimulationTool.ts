import * as z from 'zod';
import { Logger } from '../utils/logger.js';
import { McpUnity } from '../unity/mcpUnity.js';
import { McpServer } from '@modelcontextprotocol/sdk/server/mcp.js';

// Define physics simulation parameter schema
const physicsSimulationParamsSchema = z.object({
    targetObject: z.string().describe('Name or path of the GameObject to apply physics operations to'),
    physicsAction: z.enum([
        'apply_force', 'set_velocity', 'enable_gravity', 'disable_gravity',
        'set_mass', 'set_drag', 'freeze_rotation', 'unfreeze_rotation',
        'simulate_step', 'pause_simulation', 'resume_simulation'
    ]).describe('Physics operation to perform'),
    values: z.object({
        x: z.number().optional(),
        y: z.number().optional(),
        z: z.number().optional(),
        mass: z.number().optional(),
        drag: z.number().optional(),
        angularDrag: z.number().optional(),
        deltaTime: z.number().optional()
    }).optional().describe('Force vector, mass, drag, or other physics values depending on action')
});

export function registerPhysicsSimulationTool(server: McpServer, mcpUnity: McpUnity, logger: Logger) {
    const toolName = 'physics_simulation';
    const toolDescription = 'Control Unity physics simulation and Rigidbody properties - handle container movement, construction physics, vehicle dynamics';
    
    logger.info(`Registering tool: ${toolName}`);
    
    server.tool(toolName, toolDescription, physicsSimulationParamsSchema.shape, async (params: any) => {
        try {
            logger.info(`Validating ${toolName} parameters:`, JSON.stringify(params, null, 2));
            
            const validatedParams = physicsSimulationParamsSchema.parse(params);
            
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