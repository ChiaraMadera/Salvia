import { z } from 'zod'

export const loginSchema = z.object({
  email: z.string().trim().email('Ingresá un correo electrónico válido.'),
  password: z.string().min(1, 'Ingresá tu contraseña.'),
})

export type LoginInput = z.infer<typeof loginSchema>

export const accessTokenResponseSchema = z.object({
  accessToken: z.string().min(1),
})

export const currentUserSchema = z.object({
  id: z.string().min(1),
  email: z.string().email(),
})

export type CurrentUser = z.infer<typeof currentUserSchema>
