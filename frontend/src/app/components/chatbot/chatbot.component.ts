import { Component, signal, ViewChild, ElementRef, OnDestroy, AfterViewChecked } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ChatService } from '../../services/chat.service';
import { Subject } from 'rxjs';
import { takeUntil, finalize } from 'rxjs/operators';

interface Message {
  text: string;
  sender: 'user' | 'bot';
  timestamp?: Date;
  id?: string;
}

@Component({
  selector: 'app-chatbot',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './chatbot.component.html',
  styleUrls: ['./chatbot.component.css']
})
export class ChatbotComponent implements OnDestroy, AfterViewChecked {
  @ViewChild('messagesContainer') private messagesContainer!: ElementRef;
  @ViewChild('messageInput') private messageInput!: ElementRef;

  // Using signals as in original code
  isOpen = signal(false);
  messages = signal<Message[]>([]);
  newMessage = signal('');
  isLoading = signal(false);
  isTyping = signal(false);
  error = signal<string | null>(null);
  unreadCount = signal(0);

  private destroy$ = new Subject<void>();
  private messageIdCounter = 0;

  constructor(private chatService: ChatService) {
    // Add welcome message
    this.addWelcomeMessage();
  }

  ngOnDestroy() {
    this.destroy$.next();
    this.destroy$.complete();
  }

  ngAfterViewChecked() {
    if (this.isOpen()) {
      this.scrollToBottom();
    }
  }

  private addWelcomeMessage() {
    this.messages.update(msgs => [...msgs, {
      id: this.generateMessageId(),
      text: 'Hello! I\'m your TravelDesk Assistant. How can I help you with your travel plans today?',
      sender: 'bot',
      timestamp: new Date()
    }]);
  }

  private generateMessageId(): string {
    return `msg-${++this.messageIdCounter}-${Date.now()}`;
  }

  toggleChat() {
    this.isOpen.update(value => !value);

    if (this.isOpen()) {
      // Clear unread count and focus input
      this.unreadCount.set(0);
      setTimeout(() => {
        if (this.messageInput?.nativeElement) {
          this.messageInput.nativeElement.focus();
        }
      }, 300);
    }
  }

  sendMessage() {
    const message = this.newMessage().trim();

    if (!message || this.isLoading()) {
      return;
    }

    // Add user message
    const userMsg: Message = {
      id: this.generateMessageId(),
      text: message,
      sender: 'user',
      timestamp: new Date()
    };

    this.messages.update(msgs => [...msgs, userMsg]);
    this.newMessage.set('');
    this.error.set(null);

    // Show typing indicator
    this.showTypingIndicator();

    // Call API
    this.callChatAPI(message);
  }

  private showTypingIndicator() {
    this.isTyping.set(true);
    setTimeout(() => this.scrollToBottom(), 100);
  }

  private hideTypingIndicator() {
    this.isTyping.set(false);
  }

  private callChatAPI(message: string) {
    this.isLoading.set(true);

    // Add natural delay for better UX
    const delay = Math.random() * 800 + 600;

    setTimeout(() => {
      this.chatService.sendMessage(message)
        .pipe(
          takeUntil(this.destroy$),
          finalize(() => {
            this.isLoading.set(false);
            this.hideTypingIndicator();
          })
        )
        .subscribe({
          next: (response) => {
            console.log('API Response:', response); // Debug log

            // Handle the response - backend returns { response: "text" }
            const botResponse = response.response || 'I received your message.';
            this.addBotMessage(botResponse);

            // Increment unread count if chat is closed
            if (!this.isOpen()) {
              this.unreadCount.update(count => count + 1);
            }
          },
          error: (err) => {
            console.error('Chat API error:', err);
            this.error.set(err.message || 'Failed to get response');
            this.addBotMessage('I\'m sorry, I\'m having trouble connecting right now. Please try again.');
          }
        });
    }, delay);
  }

  private addBotMessage(text: string) {
    const botMessage: Message = {
      id: this.generateMessageId(),
      text: text,
      sender: 'bot',
      timestamp: new Date()
    };

    this.messages.update(msgs => [...msgs, botMessage]);
    setTimeout(() => this.scrollToBottom(), 100);
  }

  private scrollToBottom(): void {
    try {
      if (this.messagesContainer?.nativeElement) {
        const container = this.messagesContainer.nativeElement;
        container.scrollTop = container.scrollHeight;
      }
    } catch (err) {
      console.warn('Auto-scroll failed:', err);
    }
  }

  // Handle Enter key
  onKeyPress(event: KeyboardEvent) {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      this.sendMessage();
    }
  }

  // Get formatted time
  getFormattedTime(timestamp?: Date): string {
    if (!timestamp) return '';
    return timestamp.toLocaleTimeString([], { 
      hour: '2-digit', 
      minute: '2-digit',
      hour12: true 
    });
  }

  // Clear error
  clearError() {
    this.error.set(null);
  }

  // Get current values for template (signal access)
  getCurrentMessages() {
    return this.messages();
  }

  getCurrentNewMessage() {
    return this.newMessage();
  }

  updateNewMessage(value: string) {
    this.newMessage.set(value);
  }

  trackByMessage(index: number, message: Message): string {
    return message.id || index.toString();
  }

  sendPredefinedMessage(message: string) {
    this.newMessage.set(message);
    this.sendMessage();
  }
}