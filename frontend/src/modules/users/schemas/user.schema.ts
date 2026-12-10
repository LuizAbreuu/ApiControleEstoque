import { z } from 'zod';

const passwordRule = z
  .string()
  .min(8, 'A senha deve ter no mínimo 8 caracteres')
  .regex(/[A-Z]/, 'A senha deve conter ao menos uma letra maiúscula')
  .regex(/[a-z]/, 'A senha deve conter ao menos uma letra minúscula')
  .regex(/[0-9]/, 'A senha deve conter ao menos um número');

const baseUserSchema = z.object({
  name: z.string().min(3, 'Nome deve ter no mínimo 3 caracteres'),
  email: z.string().email('E-mail inválido'),
  role: z.enum(['Admin', 'Employee']),
  isActive: z.boolean().default(true),
});

/** Criação: senha obrigatória. */
export const createUserSchema = baseUserSchema.extend({
  password: passwordRule,
});

/** Edição: senha opcional (vazia = mantém a atual). */
export const updateUserSchema = baseUserSchema.extend({
  password: passwordRule.optional().or(z.literal('')),
});

export type UserFormInput = z.input<typeof updateUserSchema>;
export type UserFormData = z.output<typeof updateUserSchema>;
