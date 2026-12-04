import type { components } from './generated/schema';

type Schemas = components['schemas'];

export type GamePlayer = Schemas['gamePlayer'];
export type LoginRequest = Schemas['loginRequest'];
export type RegisterRequest = Schemas['registerRequest'];
export type GuestLoginRequest = Schemas['guestLoginRequest'];
export type AuthResponse = Schemas['authResponse'];

export type Theme = GamePlayer['theme'];
export type IconType = GamePlayer['icon'];
export type PlayerType = GamePlayer['type'];
export type PlayerRole = GamePlayer['role'];
export type ProfileData = Pick<GamePlayer, 'theme' | 'icon' | 'language'>;
export type ProfileUpdateRequest = Partial<ProfileData>;
